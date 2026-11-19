namespace RobRun.Client.Features.Clan.Domain;

public static class ClanPermissionsPreview
{
    public const int War = 1;
    public const int Invite = 2;
    public const int Kick = 4;
    public const int ManageRoles = 8;
    public const int UseHouse = 16;
    public const int Claim = 32;
    public const int Taxes = 64;
    public const int Treasury = 128;
    public const int Declare = 256;

    public static readonly (int Bit, string Title)[] All =
    [
        (War, "КВ"),
        (Invite, "Приглашать"),
        (Kick, "Исключать"),
        (ManageRoles, "Управлять ролями"),
        (UseHouse, "Дом клана"),
        (Claim, "Притязания"),
        (Taxes, "Налоги"),
        (Treasury, "Казна"),
        (Declare, "Объявить дом")
    ];

    public static bool Has(int flags, int bit) => (flags & bit) == bit;

    public static bool CanKick(int myFlags, int myPriority, int targetPriority, bool targetIsLeader) =>
        Has(myFlags, Kick) && !targetIsLeader && targetPriority < myPriority;

    public static bool CanEdit(int myFlags, int myPriority, int rolePriority, bool roleIsLeader) =>
        Has(myFlags, ManageRoles) && !roleIsLeader && rolePriority < myPriority;

    public static bool CanGrant(int myFlags, int requested) => (requested & ~myFlags) == 0 && Has(myFlags, ManageRoles);
}
