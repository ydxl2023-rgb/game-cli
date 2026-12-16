#if UNITY_EDITOR || DEVELOPMENT_BUILD
using Oathx.Entity;
using Oathx.Widget;

/// <summary>Development-only inventory inspection and credit orchestration.</summary>
public sealed partial class HomeSystem
{
    /// <summary>Refreshes the displayed ledger, optionally committing one selected credit.</summary>
    /// <param name="request">Ledger selection and optional credit.</param>
    private void OnHomeGm(ReqHomeGm request)
    {
        if (!UISystem.GetSingleton().TryGetWidget<UIHome>(out var home))
            return;

        if (request.close)
        {
            home.HideGm();
            RefreshOpening();

            return;
        }

        var entity = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        if (!entity.IsInitialized())
            return;

        bool credited = request.id > 0 && entity.village.CreditGmBalance(request.wallets,
            request.id, request.expected, request.amount);
        if (credited)
        {
            entity.RefreshVillageResources();
            Refresh();
        }

        if (!home.IsGmOpen())
            GetRuntime().SetInputEnabled(false);

        home.ShowGmBalances(entity.village.CaptureGmBalances(request.wallets), request, credited);
    }
}
#endif
