# /// script
# requires-python = ">=3.10"
# dependencies = []
# ///
"""Read the GoGoGhost knowledge cards locally. Only 'review' invokes Git."""
import argparse
import csv
import json
import os
import re
import subprocess
import sys
from collections import defaultdict
from dataclasses import dataclass
from functools import lru_cache
from pathlib import Path

SKILL = Path(__file__).resolve().parents[1]
ROOT = SKILL.parents[2]
REFS = SKILL / "references"
SYMBOL = re.compile(r"`((?:[\w-]+/)*[A-Z]\w*\.\w+)`")
HEADING = re.compile(r"^## ([a-z][a-z0-9-]+) (.+)$", re.M)


def load(path):
    return path.read_text(encoding="utf-8-sig")


@dataclass
class Card:
    key: str
    title: str
    path: Path
    line: int
    body: str

    @property
    def location(self):
        return f"{self.path.relative_to(SKILL).as_posix()}:{self.line}"

    def field(self, name):
        return next((s[len(name):].strip() for s in self.body.splitlines()
                     if s.startswith(name + "　")), "")

    @property
    def symbols(self):
        return SYMBOL.findall(self.field("入口") + " " + self.field("验证"))


def catalog():
    cards = {}
    for path in sorted(REFS.glob("*.md")):
        data = load(path)
        heads = list(HEADING.finditer(data))
        if not heads or len(heads) != len(re.findall("^## ", data, re.M)):
            raise ValueError(f"条目标题格式错误 {path.name}")
        for i, match in enumerate(heads):
            key, title = match.groups()
            if key in cards:
                raise ValueError(f"重复条目 {key}")
            end = heads[i + 1].start() if i + 1 < len(heads) else len(data)
            cards[key] = Card(key, title, path, data.count("\n", 0, match.start()) + 1,
                              data[match.start():end].strip())
    with (REFS / "history.tsv").open(encoding="utf-8-sig", newline="") as stream:
        history = list(csv.DictReader(stream, delimiter="\t"))
    if not cards or not history:
        raise ValueError("条目或历史索引为空")
    for index, row in enumerate(history, start=2):
        if (row.get("scope") not in {"base", "other"} or not row.get("cards")
                or not row.get("evidence") or None in row
                or not re.fullmatch("[0-9a-f]{40}", row.get("commit") or "")):
            raise ValueError(f"history.tsv 第 {index} 行不完整或格式异常")
    if history[0]["scope"] != "base":
        raise ValueError("history.tsv 首条必须是基线")
    return cards, history


# Ignore common question words so “为什么” cannot outrank the subject of the query.
NOISE = set("""
    gogoghost assets scripts cs unity 项目 知识 识库 查询 一下 排查 代码 问题
    为什 什么 怎么 如何 怎样 有没有 是否 哪些 影响 改动 之前 之后 可以 这个
    失败 正常 需要 哪个 一个 帮我 里面 情况 还是 没有 现在 时候 确认
""".split())


def tokens(query):
    for part in re.findall(r"[a-z0-9_]+|[\u4e00-\u9fff]+", query.lower()):
        if part in NOISE or part.isdecimal():
            continue
        if part.isascii():
            yield part
        else:
            for i in range(len(part) - 1):
                pair = part[i:i + 2]
                if pair not in NOISE:
                    yield pair


def search(cards, history, query, domain=None):
    q = query.strip().lower().replace("\\", "/")
    pool = [c for c in cards.values() if not domain or c.path.stem == domain]
    if q in cards:
        return [c for c in pool if c.key == q]
    if re.fullmatch("[0-9a-f]{7,40}", q):
        rows = [row for row in history if row["commit"].startswith(q)]
        if rows:
            return [cards[k] for row in rows for k in row["cards"].split(",")
                    if k in cards and cards[k] in pool]
        return [c for c in pool if re.search(r"\b" + q + r"\b", c.body)]
    # Rank exact references by how many methods are documented for this file.
    is_file = q.endswith(".cs")
    if is_file or re.fullmatch(r"[a-z_]\w*(?:\.\w+)?", q, re.ASCII):
        def matches(symbol):
            stem, method = symbol.split(".")
            cls = stem.rsplit("/", 1)[-1].lower()
            if not is_file:
                return q in (cls, method.lower(), cls + "." + method.lower())
            if q.rsplit("/", 1)[-1] != cls + ".cs":
                return False
            return "/" not in q or any(
                p.as_posix().lower() == q or p.as_posix().lower().endswith("/" + q.removeprefix("./"))
                for p in candidates(stem))

        counts = [(sum(map(matches, c.symbols)), c) for c in pool]
        exact = [c for n, c in sorted(counts, key=lambda item: -item[0]) if n]
        if exact or is_file:
            return exact
        if "." in q:
            return [c for c in pool if q in c.body.lower()]
    # A symbol or revision embedded in a sentence should outrank incidental words.
    entities = re.findall(r"(?<![a-z0-9_])(?:[a-z_]\w*\.\w+|[0-9a-f]{7,40})(?![a-z0-9_])", q, re.ASCII)
    terms = set(tokens(q))
    scores = []
    for c in pool:
        title = set(tokens(c.title + " " + c.key))
        aliases = set(tokens(c.field("检索词")))
        content = set(tokens(c.body))
        score = len(terms & content) + 4 * len(terms & aliases) + 6 * len(terms & title)
        if terms and q in c.body.lower():
            score += 12
        if any(entity in c.body.lower() for entity in entities):
            score += 20
        if score >= 2:
            scores.append((score, c))
    scores.sort(key=lambda pair: (-pair[0], pair[1].key))
    if not scores:
        return []
    return [c for score, c in scores if score * 4 >= scores[0][0]]


@lru_cache(None)
def sources():
    files = defaultdict(list)
    for folder in ("Scripts", "Editor", "Tests"):
        for path in (ROOT / "Assets" / folder).rglob("*.cs"):
            files[path.stem].append(path)
    return files


def candidates(stem):
    return [p for p in sources()[stem.split("/")[-1]]
            if p.as_posix().endswith("/" + stem + ".cs")]


@lru_cache(None)
def locate(symbol):
    # A folder qualifier disambiguates duplicate names such as BaseMelee/BasicMeleeEnemy.
    stem, name = symbol.split(".")
    paths = candidates(stem)
    if len(paths) != 1:
        raise ValueError(f"{symbol} 对应 {len(paths)} 个文件，请核对路径")
    path = paths[0]
    source = load(path)
    decl = (r"^[ \t]*(?:(?:private|public|internal|protected|static|virtual|sealed|override|async|new)\s+)*"
            r"(?!return\b|throw\b|await\b)[\w.<>?\[\]]+(?:,[ \t]*[\w.<>?\[\]]+)*[ \t]+" + re.escape(name) + r"(?:<\w+>)?\s*\(")
    lines = [source.count("\n", 0, m.start()) + 1 for m in re.finditer(decl, source, re.M)]
    if not lines:
        raise ValueError(f"{symbol} 未找到方法声明，请核对现行代码")
    return path.relative_to(ROOT).as_posix() + ":" + ",".join(map(str, lines))


def check(cards, history):
    issues = []
    commits = [row["commit"] for row in history]
    if len({h[:7] for h in commits}) != len(commits):
        issues.append("历史索引存在重复或七位缩写冲突")
    for row in history:
        if row["cards"] != "-":
            for key in row["cards"].split(","):
                if key not in cards:
                    issues.append(f"{row['commit']} 引用了未知条目 {key}")
    links = set()
    symbols = set()
    for c in cards.values():
        for field in ("检索词", "入口", "验证", "关联"):
            if not c.field(field):
                issues.append(f"{c.key} 缺少 {field}")
        if not SYMBOL.findall(c.field("入口")) or SYMBOL.sub("", c.field("入口")).strip():
            issues.append(f"{c.key} 代码入口缺失或格式错误")
        if not re.search("`[a-z0-9-]+`", c.field("关联")):
            issues.append(f"{c.key} 缺少关联条目")
        for key in re.findall("`([^`]+)`", c.field("关联")):
            if key not in cards or key == c.key:
                issues.append(f"{c.key} 关联异常 {key}")
        for short in re.findall("`([a-f0-9]{7})`", c.body):
            rows = [r for r in history if r["commit"].startswith(short)]
            if len(rows) != 1 or c.key not in rows[0]["cards"].split(","):
                issues.append(f"{c.key} 在提交 {short} 的索引中缺失或无法唯一定位")
        links.update((c.path.parent / p).resolve() for p in re.findall(r"\]\(([^)]+)\)", c.body))
        symbols.update(c.symbols)
    for path in sorted(links):
        if not path.is_relative_to(SKILL.parent) or not path.is_file():
            issues.append(f"引用失效 {path}")
    for s in sorted(symbols):
        try:
            locate(s)
        except ValueError as error:
            issues.append(str(error))
    cases = json.loads(load(SKILL / "evals/cases.json"))
    for key in sorted(set(cards) - {expected for _, expected in cases}):
        issues.append(f"{key} 缺少检索样例")
    for query, expected in cases:
        matches = search(cards, history, query)
        actual = matches[0].key if matches else None
        if actual != expected:
            issues.append(f"{query!r} 首条应为 {expected}，实际 {actual}")
    print(f"{len(cards)} 条知识，{len(commits)} 条提交，{len(symbols)} 个方法，"
          f"{len(links)} 个链接，{len(cases)} 个检索用例，{len(issues)} 个问题")
    for issue in issues:
        print(issue)
    return int(bool(issues))


def review(cards, history):
    def git(*args):
        return subprocess.check_output(
            ["git", "--no-optional-locks", "-c", "core.quotepath=false", *args],
            cwd=ROOT, encoding="utf-8", env={**os.environ, "GIT_NO_LAZY_FETCH": "1"}).splitlines()

    # Git access is explicit. A changed base or a shallow clone is not a clean review.
    base = {r["commit"] for r in history if r["scope"] == "base"}
    other = {r["commit"] for r in history if r["scope"] == "other"}
    head = set(git("rev-list", "HEAD"))
    if base != set(git("rev-list", history[0]["commit"])) or not base <= head:
        raise ValueError("基线与历史不一致，请检查索引、分支、浅克隆或历史改写")
    new = head - base
    outside = set(git("rev-list", "--all")) - head - other
    print(f"基线 {len(base)}，另录 {len(other)}，当前待研读 {len(new)}，其他引用新增 {len(outside)}")
    for h in sorted(new):
        print("已进入当前历史" if h in other else "当前新增", h)
    for h in sorted(outside):
        print("基线外新增", h)
    scope = ["Assets", "Packages/com.coplaydev.unity-mcp", "ProjectSettings", ".codex/skills",
             "AGENTS.md", ":(exclude).codex/skills/gogoghost-kb/**", ":(exclude)**/__pycache__/**"]
    paths = git("diff", "--no-ext-diff", "--no-textconv", "--name-only", history[0]["commit"], "--", *scope)
    paths += git("ls-files", "--others", "--exclude-standard", "--", *scope)
    owners = defaultdict(set)
    for c in cards.values():
        for symbol in c.symbols:
            for p in candidates(symbol.split(".")[0]):
                owners[p.relative_to(ROOT).as_posix()].add(c.key)
    for path in sorted(set(paths)):
        keys = sorted(owners[path])
        print(path, ", ".join(keys) if keys else "按变更内容核对")
    return int(bool(new or outside or paths))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    sub = parser.add_subparsers(dest="action", required=True)
    sub.add_parser("list", help="浏览全部主题")
    lookup = sub.add_parser("search", help="查中文、代码名、提交或会话")
    lookup.add_argument("query", nargs="+")
    lookup.add_argument("--domain", help="限定 references/ 下的文件名，不含扩展名")
    lookup.add_argument("--limit", type=int, default=5)
    sub.add_parser("read", help="展开条目和当前源码位置").add_argument("key")
    sub.add_parser("history", help="查看本地历史索引").add_argument("term", nargs="?", default="")
    sub.add_parser("check", help="核对链接、方法、历史索引和检索样例")
    sub.add_parser("review", help="仅获授权后使用 Git 只读检查待复核的变更")
    args = parser.parse_args()
    cards, history = catalog()
    if args.action == "check":
        return check(cards, history)
    if args.action == "review":
        return review(cards, history)
    if args.action == "read":
        if args.key not in cards:
            parser.error("未找到条目，请用 list 查看")
        c = cards[args.key]
        print(c.location, "\n" + c.body + "\n\n当前工作区方法位置")
        stale = False
        for s in c.symbols:
            try:
                print(s, locate(s))
            except ValueError as error:
                print("待复核", error)
                stale = True
        return int(stale)
    if args.action == "history":
        term = args.term.strip().lower()
        if re.fullmatch("[0-9a-f]{7,40}", term):
            hits = [r for r in history if r["commit"].startswith(term)]
        else:
            hits = [r for r in history if term in " ".join(r.values()).lower()]
        for r in hits:
            scope = "基线" if r["scope"] == "base" else "基线外"
            print(r["commit"][:7], scope, r["evidence"], r["cards"])
    else:
        hits = list(cards.values())
        if args.action == "search":
            if args.limit < 1 or args.domain and args.domain not in {c.path.stem for c in hits}:
                parser.error("核对 --domain 主题名或 --limit 正整数")
            query = " ".join(args.query).strip()
            if re.fullmatch("[0-9a-fA-F]{7,40}", query):
                for row in history:
                    if row["commit"].startswith(query.lower()):
                        print("基线" if row["scope"] == "base" else "基线外", row["evidence"])
            hits = search(cards, history, query, args.domain)
            if len(hits) > args.limit:
                print(f"显示前 {args.limit} 条，共 {len(hits)} 条。可用 --limit 查看更多。")
                hits = hits[:args.limit]
        for c in hits:
            print(f"{c.key:20} {c.title}  [{c.location}]")
    if not hits:
        print("未命中。用 list 浏览主题，换用实体名或 history 查提交，再查 README 和现行代码。")
        return 1
    return 0


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    try:
        sys.exit(main())
    except (OSError, ValueError, KeyError, subprocess.CalledProcessError) as exc:
        sys.exit(f"知识库查验失败，{exc}")
