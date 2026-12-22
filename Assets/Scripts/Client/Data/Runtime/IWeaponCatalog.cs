public interface IWeaponCardLookup
{
    bool TryGetWeaponCard(string cardId, out WeaponCard card);
}

public interface IWeaponCatalog : IWeaponCardLookup
{
    bool TryGetItem(string itemID, out ItemsBase item);
}
