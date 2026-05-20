$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [System.Text.UTF8Encoding]::new($false)

$inputJson = [Console]::In.ReadToEnd()
try {
    $payload = $inputJson | ConvertFrom-Json
} catch {
    exit 0
}

$filePath = $payload.tool_input.file_path
if (-not $filePath) { exit 0 }

$blocked = @(
    '.meta', '.unity', '.prefab', '.asset', '.controller',
    '.anim', '.mat', '.preset', '.inputactions', '.lighting', '.navmesh'
)
$ext = [System.IO.Path]::GetExtension($filePath).ToLower()

if ($blocked -contains $ext) {
    $reason = "Refusing to edit Unity asset file ($ext). These files are managed by Unity Editor (binary YAML, order-sensitive, GUID-linked) -- hand-editing breaks asset references and serialized data. Ask the user to make this change inside Unity Editor instead, or describe what needs to change so the user can do it in the Inspector."
    $output = @{
        hookSpecificOutput = @{
            hookEventName            = 'PreToolUse'
            permissionDecision       = 'deny'
            permissionDecisionReason = $reason
        }
    } | ConvertTo-Json -Depth 5 -Compress
    Write-Output $output
}

exit 0
