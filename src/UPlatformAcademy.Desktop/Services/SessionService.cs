using System;
using UPlatformAcademy.Desktop.Models;

namespace UPlatformAcademy.Desktop.Services;

public sealed class SessionService
{
    public User? CurrentUser { get; private set; }
    public bool IsAuthenticated => CurrentUser is not null;
    public bool IsAdmin => CurrentUser?.Role == UserRole.Admin;

    public event Action? SessionChanged;

    public void SetCurrentUser(User? user)
    {
        CurrentUser = user;
        SessionChanged?.Invoke();
    }

    public void SignOut() => SetCurrentUser(null);
}