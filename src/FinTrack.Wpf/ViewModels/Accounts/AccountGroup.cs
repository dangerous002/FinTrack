using FinTrack.Application.Dto;

namespace FinTrack.Wpf.ViewModels;

/// <summary>Группа счетов одного типа на странице «Счета»: заголовок, итог и сами счета.</summary>
public sealed record AccountGroup(string Title, decimal Total, IReadOnlyList<AccountBalanceDto> Accounts);