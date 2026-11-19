using RobRun.Client.Contracts;

namespace RobRun.Client.Features.Supplies.Domain;

public static class SupplyCanBuyPreview
{
    public static bool CanBuy(MeDto me, HouseDto house, SupplyDto supply)
    {
        if (!house.CanAccess) return false;
        if (me.Studies.Contains(supply.Id)) return true;
        return house.Pool.Contains(supply.Id);
    }

    public static bool CanStudy(MeDto me, HouseDto house)
    {
        if (house.Kind == "Personal") return house.OwnerId == me.Player.Id;
        if (house.Kind == "Clan" && me.Clan is not null)
            return Clan.Domain.ClanPermissionsPreview.Has(me.Clan.MyFlags, Clan.Domain.ClanPermissionsPreview.UseHouse);
        return false;
    }
}
