using appBLXgiaothong.Api;
using System.Collections.ObjectModel;

namespace appBLXgiaothong;

public partial class AdminPage : ContentPage
{
    private enum AdminTab
    {
        Users,
        Audit
    }

    private readonly AdminUsersApi _adminApi;
    private readonly AuthApi _authApi;
    private readonly ObservableCollection<AdminUserVm> _userItems = new();
    private readonly ObservableCollection<AuditLogVm> _auditItems = new();
    private AdminTab _currentTab = AdminTab.Users;
    private int _usersPage = 1;
    private int _usersPageSize = 20;
    private int _usersTotal = 0;
    private int _auditPage = 1;
    private int _auditPageSize = 20;
    private int _auditTotal = 0;
    private CancellationTokenSource? _usersSearchDebounceCts;
    private CancellationTokenSource? _auditSearchDebounceCts;
    private bool _isInitialized;
    private int _usersLoadVersion;
    private int _auditLoadVersion;

    public AdminPage(AdminUsersApi adminApi, AuthApi authApi)
    {
        _adminApi = adminApi;
        _authApi = authApi;
        InitializeComponent();
        UsersCollection.ItemsSource = _userItems;
        AuditCollection.ItemsSource = _auditItems;
        RoleFilterPicker.SelectedIndex = 0;
        StatusFilterPicker.SelectedIndex = 0;
        UsersPageSizePicker.SelectedIndex = 0;
        AuditPageSizePicker.SelectedIndex = 0;
        _isInitialized = true;
        UpdatePagerButtons();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await ReloadCurrentTabAsync(resetPage: true);
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _usersSearchDebounceCts?.Cancel();
        _auditSearchDebounceCts?.Cancel();
    }

    private async Task ReloadCurrentTabAsync(bool resetPage)
    {
        if (_currentTab == AdminTab.Users)
        {
            if (resetPage) _usersPage = 1;
            await LoadUsersAsync();
        }
        else
        {
            if (resetPage) _auditPage = 1;
            await LoadAuditAsync();
        }
    }

    private string? GetSelectedRole()
    {
        return RoleFilterPicker.SelectedIndex switch
        {
            1 => "admin",
            2 => "student",
            _ => null
        };
    }

    private bool? GetSelectedIsActive()
    {
        return StatusFilterPicker.SelectedIndex switch
        {
            1 => true,
            2 => false,
            _ => null
        };
    }

    private async Task LoadUsersAsync()
    {
        var version = ++_usersLoadVersion;
        SetLoading(true);
        try
        {
            var resp = await _adminApi.GetUsersAsync(
                search: SearchUsers.Text,
                role: GetSelectedRole(),
                isActive: GetSelectedIsActive(),
                page: _usersPage,
                pageSize: _usersPageSize);
            if (version != _usersLoadVersion)
                return;
            _usersTotal = resp.Total;
            _userItems.Clear();
            var usersOffset = (_usersPage - 1) * _usersPageSize;
            for (var i = 0; i < resp.Items.Count; i++)
                _userItems.Add(AdminUserVm.From(resp.Items[i], usersOffset + i + 1));
            var totalPages = Math.Max(1, (int)Math.Ceiling((double)_usersTotal / _usersPageSize));
            FooterLabel.Text = $"Users • Trang {_usersPage}/{totalPages} • {_userItems.Count}/{_usersTotal} bản ghi";
            UpdatePagerButtons();
        }
        catch (ApiException ex)
        {
            await DisplayAlert("Lỗi", ex.TryGetServerMessage() ?? "Không tải được danh sách user.", "OK");
        }
        finally
        {
            SetLoading(false);
            UpdatePagerButtons();
        }
    }

    private async Task LoadAuditAsync()
    {
        var version = ++_auditLoadVersion;
        SetLoading(true);
        try
        {
            var resp = await _adminApi.GetAuditLogsAsync(
                eventType: SearchAudit.Text,
                page: _auditPage,
                pageSize: _auditPageSize);
            if (version != _auditLoadVersion)
                return;
            _auditTotal = resp.Total;
            _auditItems.Clear();
            var auditOffset = (_auditPage - 1) * _auditPageSize;
            for (var i = 0; i < resp.Items.Count; i++)
                _auditItems.Add(AuditLogVm.From(resp.Items[i], auditOffset + i + 1));
            var totalPages = Math.Max(1, (int)Math.Ceiling((double)_auditTotal / _auditPageSize));
            FooterLabel.Text = $"Audit • Trang {_auditPage}/{totalPages} • {_auditItems.Count}/{_auditTotal} bản ghi";
            UpdatePagerButtons();
        }
        catch (ApiException ex)
        {
            await DisplayAlert("Lỗi", ex.TryGetServerMessage() ?? "Không tải được audit logs.", "OK");
        }
        finally
        {
            SetLoading(false);
            UpdatePagerButtons();
        }
    }

    private void SwitchTab(AdminTab tab)
    {
        _currentTab = tab;
        var isUsers = tab == AdminTab.Users;
        UsersPanel.IsVisible = isUsers;
        AuditPanel.IsVisible = !isUsers;
        UsersTabButton.BackgroundColor = isUsers ? Color.FromArgb("#1A237E") : Color.FromArgb("#DDDDDD");
        UsersTabButton.TextColor = isUsers ? Colors.White : Colors.Black;
        AuditTabButton.BackgroundColor = !isUsers ? Color.FromArgb("#1A237E") : Color.FromArgb("#DDDDDD");
        AuditTabButton.TextColor = !isUsers ? Colors.White : Colors.Black;
        UpdatePagerButtons();
    }

    private async void OnUsersTabClicked(object sender, EventArgs e)
    {
        SwitchTab(AdminTab.Users);
        await ReloadCurrentTabAsync(resetPage: false);
    }

    private async void OnAuditTabClicked(object sender, EventArgs e)
    {
        SwitchTab(AdminTab.Audit);
        await ReloadCurrentTabAsync(resetPage: false);
    }

    private async void OnSearchPressed(object sender, EventArgs e)
    {
        _usersPage = 1;
        await LoadUsersAsync();
    }

    private async void OnReloadClicked(object sender, EventArgs e)
    {
        await ReloadCurrentTabAsync(resetPage: true);
    }

    private async void OnUserFilterChanged(object sender, EventArgs e)
    {
        if (!_isInitialized)
            return;
        _usersPage = 1;
        await LoadUsersAsync();
    }

    private async void OnAuditSearchPressed(object sender, EventArgs e)
    {
        _auditPage = 1;
        await LoadAuditAsync();
    }

    private async void OnAuditReloadClicked(object sender, EventArgs e)
    {
        _auditPage = 1;
        await LoadAuditAsync();
    }

    private async void OnUsersSearchTextChanged(object sender, TextChangedEventArgs e)
    {
        await DebounceSearchAsync(isUsersSearch: true);
    }

    private async void OnAuditSearchTextChanged(object sender, TextChangedEventArgs e)
    {
        await DebounceSearchAsync(isUsersSearch: false);
    }

    private async Task DebounceSearchAsync(bool isUsersSearch)
    {
        var cts = new CancellationTokenSource();
        if (isUsersSearch)
        {
            _usersSearchDebounceCts?.Cancel();
            _usersSearchDebounceCts = cts;
        }
        else
        {
            _auditSearchDebounceCts?.Cancel();
            _auditSearchDebounceCts = cts;
        }

        try
        {
            await Task.Delay(450, cts.Token);
            if (cts.IsCancellationRequested)
                return;

            if (isUsersSearch)
            {
                _usersPage = 1;
                await LoadUsersAsync();
            }
            else
            {
                _auditPage = 1;
                await LoadAuditAsync();
            }
        }
        catch (TaskCanceledException)
        {
        }
    }

    private async void OnUsersPageSizeChanged(object sender, EventArgs e)
    {
        if (!_isInitialized)
            return;
        _usersPageSize = UsersPageSizePicker.SelectedIndex switch
        {
            1 => 50,
            2 => 100,
            _ => 20
        };
        _usersPage = 1;
        await LoadUsersAsync();
    }

    private async void OnAuditPageSizeChanged(object sender, EventArgs e)
    {
        if (!_isInitialized)
            return;
        _auditPageSize = AuditPageSizePicker.SelectedIndex switch
        {
            1 => 50,
            2 => 100,
            _ => 20
        };
        _auditPage = 1;
        await LoadAuditAsync();
    }

    private async void OnCreateUserClicked(object sender, EventArgs e)
    {
        var username = await DisplayPromptAsync("Tạo tài khoản", "Username:");
        if (string.IsNullOrWhiteSpace(username)) return;

        var password = await DisplayPromptAsync("Tạo tài khoản", "Mật khẩu (>= 6 ký tự):");
        if (string.IsNullOrWhiteSpace(password)) return;

        var email = await DisplayPromptAsync("Tạo tài khoản", "Email (tùy chọn):");
        var fullName = await DisplayPromptAsync("Tạo tài khoản", "Họ tên (tùy chọn):");
        var isAdmin = await DisplayAlert("Role", "Tạo user với quyền admin?", "Admin", "Student");

        try
        {
            // Reuse register endpoint for quick create from MAUI admin screen.
            await _authApi.RegisterAsync(new RegisterRequest
            {
                Username = username.Trim(),
                Password = password,
                Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim(),
                FullName = string.IsNullOrWhiteSpace(fullName) ? null : fullName.Trim()
            });

            if (isAdmin)
            {
                var created = await _adminApi.GetUsersAsync(search: username.Trim(), page: 1, pageSize: 5);
                var target = created.Items.FirstOrDefault(x => string.Equals(x.Username, username.Trim(), StringComparison.OrdinalIgnoreCase));
                if (target != null)
                    await _adminApi.UpdateUserRoleAsync(target.Id, "admin");
            }

            await DisplayAlert("Thành công", "Đã tạo tài khoản.", "OK");
            await LoadUsersAsync();
        }
        catch (ApiException ex)
        {
            await DisplayAlert("Lỗi", ex.TryGetServerMessage() ?? "Tạo tài khoản thất bại.", "OK");
        }
    }

    private async void OnToggleRoleClicked(object sender, EventArgs e)
    {
        if (sender is not Button btn || btn.CommandParameter is not int id)
            return;
        var target = _userItems.FirstOrDefault(x => x.Id == id);
        if (target == null) return;

        var role = target.IsAdmin ? "student" : "admin";
        var ok = await DisplayAlert("Xác nhận", $"Đổi role của '{target.Username}' thành '{role}'?", "Đổi", "Hủy");
            if (!ok) return;

        try
        {
            await _adminApi.UpdateUserRoleAsync(id, role);
            await LoadUsersAsync();
        }
        catch (ApiException ex)
        {
            await DisplayAlert("Lỗi", ex.TryGetServerMessage() ?? "Không cập nhật được role.", "OK");
        }
    }

    private async void OnToggleActiveClicked(object sender, EventArgs e)
    {
        if (sender is not Button btn || btn.CommandParameter is not int id)
            return;
        var target = _userItems.FirstOrDefault(x => x.Id == id);
        if (target == null) return;

        var nextStatus = !target.IsActive;
        var ok = await DisplayAlert("Xác nhận", $"{(nextStatus ? "Mở khóa" : "Khóa")} tài khoản '{target.Username}'?", "OK", "Hủy");
        if (!ok) return;

        try
        {
            await _adminApi.UpdateUserStatusAsync(id, nextStatus);
            await LoadUsersAsync();
        }
        catch (ApiException ex)
        {
            await DisplayAlert("Lỗi", ex.TryGetServerMessage() ?? "Không cập nhật được trạng thái.", "OK");
        }
    }

    private async void OnResetPasswordClicked(object sender, EventArgs e)
    {
        if (sender is not Button btn || btn.CommandParameter is not int id)
            return;
        var target = _userItems.FirstOrDefault(x => x.Id == id);
        if (target == null) return;

        var password = await DisplayPromptAsync("Reset mật khẩu", $"Mật khẩu mới cho {target.Username}:", maxLength: 128);
        if (string.IsNullOrWhiteSpace(password))
            return;

        try
        {
            await _adminApi.ResetPasswordAsync(id, password);
            await DisplayAlert("Thành công", "Đã reset mật khẩu và revoke sessions.", "OK");
        }
        catch (ApiException ex)
        {
            await DisplayAlert("Lỗi", ex.TryGetServerMessage() ?? "Reset mật khẩu thất bại.", "OK");
        }
    }

    private void SetLoading(bool isLoading)
    {
        LoadingOverlay.IsVisible = isLoading;
        if (isLoading)
        {
            FirstPageButton.IsEnabled = false;
            PrevPageButton.IsEnabled = false;
            NextPageButton.IsEnabled = false;
            LastPageButton.IsEnabled = false;
        }
    }

    private void UpdatePagerButtons()
    {
        if (_currentTab == AdminTab.Users)
        {
            var totalPages = Math.Max(1, (int)Math.Ceiling((double)_usersTotal / _usersPageSize));
            var canGoPrev = _usersPage > 1;
            var canGoNext = _usersPage < totalPages;
            FirstPageButton.IsEnabled = canGoPrev;
            PrevPageButton.IsEnabled = canGoPrev;
            NextPageButton.IsEnabled = canGoNext;
            LastPageButton.IsEnabled = canGoNext;
            return;
        }

        var auditTotalPages = Math.Max(1, (int)Math.Ceiling((double)_auditTotal / _auditPageSize));
        var canGoPrevAudit = _auditPage > 1;
        var canGoNextAudit = _auditPage < auditTotalPages;
        FirstPageButton.IsEnabled = canGoPrevAudit;
        PrevPageButton.IsEnabled = canGoPrevAudit;
        NextPageButton.IsEnabled = canGoNextAudit;
        LastPageButton.IsEnabled = canGoNextAudit;
    }

    private async void OnFirstPageClicked(object sender, EventArgs e)
    {
        if (_currentTab == AdminTab.Users)
        {
            if (_usersPage <= 1) return;
            _usersPage = 1;
            await LoadUsersAsync();
            return;
        }

        if (_auditPage <= 1) return;
        _auditPage = 1;
        await LoadAuditAsync();
    }

    private async void OnPrevPageClicked(object sender, EventArgs e)
    {
        if (_currentTab == AdminTab.Users)
        {
            if (_usersPage <= 1) return;
            _usersPage--;
            await LoadUsersAsync();
        }
        else
        {
            if (_auditPage <= 1) return;
            _auditPage--;
            await LoadAuditAsync();
        }
    }

    private async void OnNextPageClicked(object sender, EventArgs e)
    {
        if (_currentTab == AdminTab.Users)
        {
            var totalPages = Math.Max(1, (int)Math.Ceiling((double)_usersTotal / _usersPageSize));
            if (_usersPage >= totalPages) return;
            _usersPage++;
            await LoadUsersAsync();
        }
        else
        {
            var totalPages = Math.Max(1, (int)Math.Ceiling((double)_auditTotal / _auditPageSize));
            if (_auditPage >= totalPages) return;
            _auditPage++;
            await LoadAuditAsync();
        }
    }

    private async void OnLastPageClicked(object sender, EventArgs e)
    {
        if (_currentTab == AdminTab.Users)
        {
            var totalPages = Math.Max(1, (int)Math.Ceiling((double)_usersTotal / _usersPageSize));
            if (_usersPage >= totalPages) return;
            _usersPage = totalPages;
            await LoadUsersAsync();
            return;
        }

        var auditTotalPages = Math.Max(1, (int)Math.Ceiling((double)_auditTotal / _auditPageSize));
        if (_auditPage >= auditTotalPages) return;
        _auditPage = auditTotalPages;
        await LoadAuditAsync();
    }

    private sealed class AdminUserVm
    {
        public int Id { get; init; }
        public string RowText { get; init; } = "";
        public string Username { get; init; } = "";
        public bool IsAdmin { get; init; }
        public bool IsActive { get; init; }
        public string Header { get; init; } = "";
        public string Meta { get; init; } = "";
        public string StatusText { get; init; } = "";
        public Color StatusColor { get; init; }
        public string RoleButtonText { get; init; } = "";
        public string ActiveButtonText { get; init; } = "";

        public static AdminUserVm From(AdminUserItemDto dto, int rowNumber)
        {
            var role = dto.Role?.Trim().ToLowerInvariant() ?? "student";
            var isAdmin = role == "admin";
            var isActive = dto.IsActive ?? true;
            var emailOrPhone = dto.Email ?? dto.Phone ?? "Không có liên hệ";
            var fullName = string.IsNullOrWhiteSpace(dto.FullName) ? "" : $" • {dto.FullName}";
            return new AdminUserVm
            {
                Id = dto.Id,
                RowText = $"#{rowNumber}",
                Username = dto.Username,
                IsAdmin = isAdmin,
                IsActive = isActive,
                Header = $"{dto.Username} ({dto.Id})",
                Meta = $"{emailOrPhone}{fullName}",
                StatusText = $"{(isAdmin ? "Admin" : "Student")} • {(isActive ? "Đang hoạt động" : "Đã khóa")}",
                StatusColor = isActive ? Colors.Green : Colors.Red,
                RoleButtonText = isAdmin ? "Hạ quyền" : "Cấp admin",
                ActiveButtonText = isActive ? "Khóa" : "Mở khóa"
            };
        }
    }

    private sealed class AuditLogVm
    {
        public string EventType { get; init; } = "";
        public string RowText { get; init; } = "";
        public string Message { get; init; } = "";
        public string Meta { get; init; } = "";
        public string SuccessText { get; init; } = "";
        public Color SuccessColor { get; init; }

        public static AuditLogVm From(AdminAuditLogItemDto dto, int rowNumber)
        {
            var createdAt = dto.CreatedAt?.ToLocalTime().ToString("dd/MM/yyyy HH:mm:ss") ?? "--";
            var userId = dto.UserId?.ToString() ?? "-";
            var ip = string.IsNullOrWhiteSpace(dto.IpAddress) ? "-" : dto.IpAddress!;
            var success = dto.Success ?? false;
            return new AuditLogVm
            {
                EventType = dto.EventType ?? "(unknown)",
                RowText = $"#{rowNumber}",
                Message = string.IsNullOrWhiteSpace(dto.Message) ? "(không có message)" : dto.Message!,
                Meta = $"UserId: {userId} • IP: {ip} • {createdAt}",
                SuccessText = success ? "Success" : "Failed",
                SuccessColor = success ? Colors.Green : Colors.Red
            };
        }
    }
}