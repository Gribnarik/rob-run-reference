using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using RobRun.Client.Contracts;
using RobRun.Client.Features.Clan.Domain;
using RobRun.Client.Features.Houses.Domain;
using RobRun.Client.Features.Me.Domain;
using RobRun.Client.Features.Supplies.Domain;
using RobRun.Client.Infrastructure;

namespace RobRun.Client.Features.Me.UI;

public sealed class PlayerColumn : Border
{
    private readonly ApiClient _api = new();
    private readonly HubLink _hub = new();
    private readonly TextBox _name;
    private readonly TextBox _password;
    private readonly TextBlock _result;
    private readonly TextBlock _summary;
    private readonly TextBlock _prices;
    private readonly TextBox _partyName;
    private readonly StackPanel _partyInvites;
    private readonly ComboBox _houses;
    private readonly TextBox _spendAmount;
    private readonly TextBox _buildName;
    private readonly ComboBox _locations;
    private readonly StackPanel _supplies;
    private readonly TextBox _clanName;
    private readonly TextBox _clanInvite;
    private readonly StackPanel _clanInvites;
    private readonly ComboBox _members;
    private readonly ComboBox _roles;
    private readonly TextBox _roleName;
    private readonly TextBox _rolePriority;
    private readonly StackPanel _flags;
    private readonly TextBlock _logs;
    private MeDto? _me;
    private int _load;

    public PlayerColumn(string title, string defaultName)
    {
        Margin = new Avalonia.Thickness(8);
        BorderBrush = Brush.Parse("#333");
        BorderThickness = new Avalonia.Thickness(1);
        _name = Box(defaultName);
        _password = Box("demo");
        _result = Block("");
        _summary = Block("Нет сессии");
        _prices = Block(HouseCatalog.Line());
        _partyName = Box("gribnarik");
        _partyInvites = new StackPanel { Spacing = 4 };
        _houses = new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch };
        _spendAmount = Box("10000");
        _buildName = Box("ящик");
        _locations = new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch };
        _supplies = new StackPanel { Spacing = 4 };
        _clanName = Box("Альфа");
        _clanInvite = Box("player3");
        _clanInvites = new StackPanel { Spacing = 4 };
        _members = new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch };
        _roles = new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch };
        _roleName = Box("Снабженец");
        _rolePriority = Box("15");
        _flags = new StackPanel();
        _logs = Block("");
        _roles.SelectionChanged += (_, _) => FillFlags();

        var root = new StackPanel { Spacing = 8, Margin = new Avalonia.Thickness(10) };
        root.Children.Add(Title(title));
        root.Children.Add(Hint("Сервер 127.0.0.1:5088, пароль демо: demo. Зелёная кнопка — подсказка клиента, решение принимает сервер."));
        root.Children.Add(Row(_name, _password));
        root.Children.Add(Row(Btn("Войти", Login), Btn("Регистрация", Register), Btn("Обновить", () => Reload())));
        root.Children.Add(_result);
        root.Children.Add(Title("О себе"));
        root.Children.Add(_summary);
        root.Children.Add(_prices);
        root.Children.Add(Title("Пачка"));
        root.Children.Add(Row(Btn("Создать", CreateParty), _partyName, Btn("Пригласить", InviteParty), Btn("Выйти", LeaveParty)));
        root.Children.Add(_partyInvites);
        root.Children.Add(Title("Дом"));
        root.Children.Add(_houses);
        root.Children.Add(Row(_spendAmount, Btn("Потратить деньги дома", Spend), _buildName, Btn("Поставить", Build)));
        root.Children.Add(Row(_locations, Btn("Купить личный дом", BuyHouse)));
        root.Children.Add(Title("Поставки"));
        root.Children.Add(_supplies);
        root.Children.Add(Btn("Миграция пулов", Migrate));
        root.Children.Add(Title("Клан"));
        root.Children.Add(Row(_clanName, Btn("Создать клан", CreateClan), _clanInvite, Btn("Пригласить", InviteClan)));
        root.Children.Add(_clanInvites);
        root.Children.Add(_members);
        root.Children.Add(Row(Btn("Исключить", Kick), Btn("Передать главу", Transfer), Btn("Выйти из клана", LeaveClan), Btn("Распустить", Disband)));
        root.Children.Add(_roles);
        root.Children.Add(Row(_roleName, _rolePriority, Btn("Сохранить роль", SaveRole), Btn("Новая роль", CreateRole), Btn("Удалить роль", DeleteRole)));
        root.Children.Add(_flags);
        root.Children.Add(Row(Btn("Назначить роль выбранному", Assign), Btn("Объявить дом", DeclareHouse), Btn("Переезд", Relocate)));
        root.Children.Add(Row(Btn("Налоги", Taxes), Btn("Притязание", Claim), Btn("КВ", War), Btn("Снять казну 1000", Withdraw)));
        root.Children.Add(Title("Журнал"));
        root.Children.Add(_logs);

        foreach (var (bit, label) in ClanPermissionsPreview.All)
            _flags.Children.Add(new CheckBox { Content = label, Tag = bit, Foreground = Brushes.White });

        Child = new ScrollViewer { Content = root };
    }

    private async Task Login() => await Auth(false);
    private async Task Register() => await Auth(true);

    private async Task Auth(bool register)
    {
        try
        {
            var env = await _api.Send<LoginDto>(HttpMethod.Post, register ? "/auth/register" : "/auth/login",
                new { name = _name.Text ?? "", password = _password.Text ?? "" });
            if (!env.Ok || env.Data is null)
            {
                Show(env.Message ?? "Отказ", false);
                return;
            }
            _api.SetToken(env.Data.Token);
            await _hub.Connect(env.Data.Token, Reload);
            Show(register ? "Регистрация выполнена" : "Вход выполнен", true);
            await Reload();
        }
        catch (Exception ex)
        {
            Show(ex.Message, false);
        }
    }

    private async Task Reload()
    {
        var ticket = Interlocked.Increment(ref _load);
        try
        {
            var env = await _api.Send<MeDto>(HttpMethod.Get, "/me");
            if (ticket != _load) return;
            if (!env.Ok || env.Data is null)
            {
                Show(env.Message ?? "Не удалось прочитать профиль", false);
                return;
            }
            _me = env.Data;
            HouseCatalog.Remember(env.Data.Locations);
            _prices.Text = "Цены домов (каталог клиента): " + HouseCatalog.Line();
            _summary.Text = MeComputed.Summary(env.Data);
            FillInvites(_partyInvites, env.Data.PartyInvites, "/party/invites/");
            FillInvites(_clanInvites, env.Data.ClanInvites, "/clan/invites/");
            FillHouses(env.Data);
            FillLocations(env.Data);
            FillSupplies(env.Data);
            FillClan(env.Data);
            _logs.Text = string.Join("\n", env.Data.HouseLog.Concat(env.Data.ClanLog));
        }
        catch (Exception ex)
        {
            if (ticket == _load) Show(ex.Message, false);
        }
    }

    private void FillHouses(MeDto me)
    {
        var prev = (_houses.SelectedItem as Pick)?.Id;
        var rows = me.Houses.Select(h => new Pick(h.Id, $"{h.Kind} {h.OwnerName} {h.Tier} #{h.Id}" + (h.CanAccess ? $" деньги {h.Money}" : " нет доступа") + (h.Structures.Count > 0 ? " / " + string.Join(",", h.Structures) : ""))).ToList();
        _houses.ItemsSource = rows;
        _houses.SelectedItem = rows.FirstOrDefault(r => r.Id == prev) ?? rows.FirstOrDefault();
    }

    private void FillLocations(MeDto me)
    {
        var prev = (_locations.SelectedItem as Pick)?.Id;
        var rows = me.Locations.Select(l => new Pick(l.Id, $"{l.Tier} — {l.HousePrice}")).ToList();
        _locations.ItemsSource = rows;
        _locations.SelectedItem = rows.FirstOrDefault(r => r.Id == prev) ?? rows.FirstOrDefault();
    }

    private void FillSupplies(MeDto me)
    {
        _supplies.Children.Clear();
        var house = SelectedHouse();
        foreach (var supply in me.Supplies)
        {
            var buy = new Button { Content = "Купить" };
            var study = new Button { Content = "Изучить" };
            if (house is not null)
            {
                Paint(buy, SupplyCanBuyPreview.CanBuy(me, house, supply));
                Paint(study, SupplyCanBuyPreview.CanStudy(me, house));
            }
            var id = supply.Id;
            buy.Click += async (_, _) => await Act(() => _api.Send<object>(HttpMethod.Post, $"/supplies/{id}/buy", new { houseId = NeedHouse() }));
            study.Click += async (_, _) => await Act(() => _api.Send<object>(HttpMethod.Post, $"/supplies/{id}/study", new { houseId = NeedHouse() }));
            var known = me.Studies.Contains(supply.Id) ? "изучено лично" : "лично не изучено";
            var pooled = house is not null && house.Pool.Contains(supply.Id) ? ", в пуле дома" : "";
            _supplies.Children.Add(Row(new TextBlock
            {
                Text = $"{supply.Name}: изучение {supply.StudyPrice}, покупка {supply.BuyPrice}. {known}{pooled}",
                Foreground = Brushes.White,
                VerticalAlignment = VerticalAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                Width = 280
            }, study, buy));
        }
    }

    private void FillClan(MeDto me)
    {
        var memberPrev = (_members.SelectedItem as Pick)?.Id;
        var rolePrev = (_roles.SelectedItem as Pick)?.Id;
        var members = me.Clan?.Members.Select(m => new Pick(m.PlayerId, $"{m.Name} / {m.RoleName} / {m.Priority}")).ToList() ?? [];
        var roles = me.Clan?.Roles.Select(r => new Pick(r.Id, $"{r.Name} / {r.Priority}" + (r.IsPreset ? " / пресет" : ""))).ToList() ?? [];
        _members.ItemsSource = members;
        _roles.ItemsSource = roles;
        _members.SelectedItem = members.FirstOrDefault(m => m.Id == memberPrev) ?? members.FirstOrDefault();
        _roles.SelectedItem = roles.FirstOrDefault(r => r.Id == rolePrev) ?? roles.FirstOrDefault();
        FillFlags();
    }

    private void FillFlags()
    {
        var role = SelectedRole();
        foreach (var child in _flags.Children)
        {
            if (child is not CheckBox box || box.Tag is not int bit) continue;
            box.IsChecked = role is not null && ClanPermissionsPreview.Has(role.Flags, bit);
        }
        var me = _me?.Clan;
        var can = me is not null && role is not null && ClanPermissionsPreview.CanEdit(me.MyFlags, me.MyPriority, role.Priority, role.IsLeader);
        foreach (var child in _flags.Children)
            if (child is CheckBox box)
                box.Foreground = can ? Brushes.LightGreen : Brushes.Gray;
    }

    private void FillInvites(StackPanel panel, List<InviteDto> invites, string path)
    {
        panel.Children.Clear();
        foreach (var invite in invites)
        {
            var id = invite.Id;
            var button = Btn($"Принять от {invite.FromName} ({invite.Detail})", () => Act(() => _api.Send<object>(HttpMethod.Post, path + id + "/accept", new { })));
            Paint(button, true);
            panel.Children.Add(button);
        }
    }

    private async Task CreateParty() => await Act(() => _api.Send<object>(HttpMethod.Post, "/party", new { }));
    private async Task InviteParty() => await Act(() => _api.Send<object>(HttpMethod.Post, "/party/invite", new { name = _partyName.Text ?? "" }));
    private async Task LeaveParty() => await Act(() => _api.Send<object>(HttpMethod.Post, "/party/leave", new { }));
    private async Task Spend() => await Act(() => _api.Send<object>(HttpMethod.Post, $"/houses/{NeedHouseId()}/spend", new { amount = long.Parse(_spendAmount.Text ?? "0") }));
    private async Task Build() => await Act(() => _api.Send<object>(HttpMethod.Post, $"/houses/{NeedHouseId()}/structures", new { name = _buildName.Text ?? "" }));
    private async Task BuyHouse() => await Act(() => _api.Send<object>(HttpMethod.Post, "/houses/buy", new { locationId = NeedLocation() }));
    private async Task Migrate() => await Act(() => _api.Send<object>(HttpMethod.Post, "/supplies/migrate", new { }));
    private async Task CreateClan() => await Act(() => _api.Send<object>(HttpMethod.Post, "/clan", new { name = _clanName.Text ?? "" }));
    private async Task InviteClan() => await Act(() => _api.Send<object>(HttpMethod.Post, "/clan/invite", new { name = _clanInvite.Text ?? "" }));
    private async Task Kick() => await Act(() => _api.Send<object>(HttpMethod.Post, "/clan/kick", new { playerId = NeedMember() }));
    private async Task Transfer() => await Act(() => _api.Send<object>(HttpMethod.Post, "/clan/transfer", new { playerId = NeedMember() }));
    private async Task LeaveClan() => await Act(() => _api.Send<object>(HttpMethod.Post, "/clan/leave", new { }));
    private async Task Disband() => await Act(() => _api.Send<object>(HttpMethod.Post, "/clan/disband", new { }));
    private async Task DeclareHouse() => await Act(() => _api.Send<object>(HttpMethod.Post, "/clan/house", new { locationId = NeedLocation() }));
    private async Task Relocate() => await Act(() => _api.Send<object>(HttpMethod.Post, "/clan/relocate", new { locationId = NeedLocation() }));
    private async Task Taxes() => await Act(() => _api.Send<object>(HttpMethod.Post, "/clan/taxes", new { }));
    private async Task Claim() => await Act(() => _api.Send<object>(HttpMethod.Post, "/clan/claims", new { }));
    private async Task War() => await Act(() => _api.Send<object>(HttpMethod.Post, "/clan/war", new { }));
    private async Task Withdraw() => await Act(() => _api.Send<object>(HttpMethod.Post, "/clan/treasury", new { amount = 1000 }));
    private async Task Assign() => await Act(() => _api.Send<object>(HttpMethod.Post, $"/clan/members/{NeedMember()}/role", new { roleId = NeedRoleId() }));

    private async Task SaveRole()
    {
        var role = SelectedRole();
        if (role is null) { Show("Роль не выбрана", false); return; }
        await Act(() => _api.Send<object>(HttpMethod.Put, $"/clan/roles/{role.Id}", new { name = role.Name, priority = role.Priority, flags = ReadFlags() }));
    }

    private async Task CreateRole() => await Act(() => _api.Send<object>(HttpMethod.Post, "/clan/roles",
        new { name = _roleName.Text ?? "", priority = int.Parse(_rolePriority.Text ?? "0"), flags = ReadFlags() }));

    private async Task DeleteRole() => await Act(() => _api.Send<object>(HttpMethod.Delete, $"/clan/roles/{NeedRoleId()}"));

    private int ReadFlags()
    {
        var flags = 0;
        foreach (var child in _flags.Children)
            if (child is CheckBox { IsChecked: true, Tag: int bit })
                flags |= bit;
        return flags;
    }

    private HouseDto? SelectedHouse()
    {
        var id = (_houses.SelectedItem as Pick)?.Id;
        return _me?.Houses.FirstOrDefault(h => h.Id == id);
    }

    private RoleDto? SelectedRole()
    {
        var id = (_roles.SelectedItem as Pick)?.Id;
        return _me?.Clan?.Roles.FirstOrDefault(r => r.Id == id);
    }

    private int NeedHouseId() => (_houses.SelectedItem as Pick)?.Id ?? throw new InvalidOperationException("Дом не выбран");
    private int NeedHouse() => NeedHouseId();
    private int NeedLocation() => (_locations.SelectedItem as Pick)?.Id ?? throw new InvalidOperationException("Локация не выбрана");
    private int NeedMember() => (_members.SelectedItem as Pick)?.Id ?? throw new InvalidOperationException("Игрок не выбран");
    private int NeedRoleId() => (_roles.SelectedItem as Pick)?.Id ?? throw new InvalidOperationException("Роль не выбрана");

    private async Task Act(Func<Task<ApiEnvelope<object>>> call)
    {
        try
        {
            var env = await call();
            Show(env.Message ?? env.Error ?? (env.Ok ? "Готово" : "Отказ"), env.Ok);
            await Reload();
        }
        catch (Exception ex)
        {
            Show(ex.Message, false);
        }
    }

    private void Show(string text, bool ok)
    {
        _result.Text = text;
        _result.Foreground = ok ? Brushes.LightGreen : Brushes.IndianRed;
    }

    private static TextBox Box(string text) => new() { Text = text, MinWidth = 120 };

    private static TextBlock Block(string text) => new()
    {
        Text = text,
        Foreground = Brushes.White,
        TextWrapping = TextWrapping.Wrap
    };

    private static TextBlock Title(string text) => new()
    {
        Text = text,
        Foreground = Brushes.White,
        FontSize = 16
    };

    private static TextBlock Hint(string text) => new()
    {
        Text = text,
        Foreground = Brushes.Gray,
        TextWrapping = TextWrapping.Wrap
    };

    private static Button Btn(string text, Func<Task> click)
    {
        var button = new Button { Content = text, Margin = new Avalonia.Thickness(0, 0, 6, 0) };
        button.Click += async (_, _) => await click();
        return button;
    }

    private static void Paint(Button button, bool preview)
    {
        button.Background = new SolidColorBrush(preview ? Color.Parse("#1B5E20") : Color.Parse("#424242"));
        button.Foreground = Brushes.White;
    }

    private static StackPanel Row(params Control[] controls)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        foreach (var control in controls)
            row.Children.Add(control);
        return row;
    }

    private sealed record Pick(int Id, string Title)
    {
        public override string ToString() => Title;
    }
}
