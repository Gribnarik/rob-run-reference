using RobRun.Client.Contracts;

namespace RobRun.Client.Features.Me.Domain;

public static class MeComputed
{
    public static string Summary(MeDto me)
    {
        var party = me.PartyId is null
            ? "не в пачке"
            : "пачка: " + string.Join(", ", me.PartyMembers.Select(m => m.Name));
        var studies = me.Studies.Count == 0
            ? "изучений нет"
            : "изучено: " + string.Join(", ", me.Supplies.Where(s => me.Studies.Contains(s.Id)).Select(s => s.Name));
        var clan = me.Clan is null
            ? "клана нет"
            : $"клан {me.Clan.Name}, роль {me.Clan.MyRoleName}, казна {me.Clan.Treasury}";
        var items = me.Items.Count == 0 ? "предметов нет" : $"предметов: {me.Items.Count}";
        return $"{me.Player.Name}, деньги {me.Player.Money}. {party}. {studies}. {items}. {clan}.";
    }
}
