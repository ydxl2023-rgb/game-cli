using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
/// <summary>Requests a development ledger refresh or a credit to one displayed row.</summary>
public sealed class ReqHomeGm : UIRequestEvent
{
    /// <summary>Releases this modal's ownership of world input.</summary>
    public bool close
    { get; set; }

    /// <summary>True for personal wallets.</summary>
    public bool wallets
    { get; set; }

    /// <summary>Selected identity, zero to refresh.</summary>
    public int id
    { get; set; }

    /// <summary>Balance at click time.</summary>
    public long expected
    { get; set; }

    /// <summary>Positive credit to apply.</summary>
    public int amount
    { get; set; }
}
#endif

/// <summary>Development-only controls in the authored Home safe area.</summary>
public sealed partial class UIHome
{
    // AssetBundles and players must serialize identical references regardless of development symbols.
    /// <summary>Right corner entry, inactive in the prefab.</summary>
    [SerializeField]
    private Button gmOpen;

    /// <summary>Modal, including the full-screen raycast blocker.</summary>
    [SerializeField]
    private GameObject gmPanel;

    /// <summary>Dismissal control.</summary>
    [SerializeField]
    private Button gmClose;

    /// <summary>Village inventory tab.</summary>
    [SerializeField]
    private Button gmItems;

    /// <summary>Owned hero gold tab.</summary>
    [SerializeField]
    private Button gmWallets;

    /// <summary>Resource name or ID filter.</summary>
    [SerializeField]
    private InputField gmSearch;

    /// <summary>Positive integer credit.</summary>
    [SerializeField]
    private InputField gmQuantity;

    /// <summary>Author-provided synonyms for localized catalog entries.</summary>
    [SerializeField]
    private string[] gmAliases;

    /// <summary>Back one page.</summary>
    [SerializeField]
    private Button gmPrevious;

    /// <summary>Forward one page.</summary>
    [SerializeField]
    private Button gmNext;

    /// <summary>Page counter.</summary>
    [SerializeField]
    private Text gmPageLabel;

    /// <summary>Static no-results label.</summary>
    [SerializeField]
    private GameObject gmEmpty;

    /// <summary>Static invalid-amount or stale-balance prompt.</summary>
    [SerializeField]
    private GameObject gmInvalid;

    /// <summary>Most recent successful credit.</summary>
    [SerializeField]
    private Text gmResult;

    /// <summary>Localized resource or hero labels.</summary>
    [SerializeField]
    private Text[] gmNames;

    /// <summary>Individual account balances.</summary>
    [SerializeField]
    private Text[] gmAmounts;

    /// <summary>Action per visible row.</summary>
    [SerializeField]
    private Button[] gmAdd;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    /// <summary>Actual ledger selected in this window.</summary>
    private bool gmPersonal;

    /// <summary>Current page index.</summary>
    private int gmPage;

    /// <summary>Detached ledger for local filtering.</summary>
    private HomeGmBalance[] gmBalances;

    /// <summary>Rows matching the current filter.</summary>
    private HomeGmBalance[] gmMatches;

    /// <summary>Checks whether the development modal currently owns world input.</summary>
    /// <returns>True while its authored panel is active.</returns>
    internal bool IsGmOpen()
    {
        return gmPanel && gmPanel.activeInHierarchy;
    }

    /// <summary>Hides the modal and discards detached data.</summary>
    internal void HideGm()
    {
        gmPanel.SetActive(false);
        gmBalances = null;
        gmMatches = null;
    }

    /// <summary>Displays inventory or wallets after a synchronous read or credit.</summary>
    /// <param name="balances">Latest balances.</param>
    /// <param name="request">Choice behind this refresh.</param>
    /// <param name="credited">Whether an actual credit succeeded.</param>
    internal void ShowGmBalances(HomeGmBalance[] balances, ReqHomeGm request, bool credited)
    {
        gmBalances = balances;
        gmPersonal = request.wallets;
        gmItems.interactable = gmPersonal;
        gmWallets.interactable = !gmPersonal;
        if (request.id == 0)
        {
            gmSearch.SetTextWithoutNotify(string.Empty);
            gmQuantity.SetTextWithoutNotify("1");
            gmPage = 0;
        }

        gmPanel.SetActive(true);
        RefreshGmRows();
        gmInvalid.SetActive(request.id != 0 && !credited);
        if (credited)
        {
            var row = balances.First(item => item.id == request.id);
            gmResult.text = CommonText.Get(row.nameId) + "   +" + request.amount + "   →   " + row.balance;
        }
    }

    /// <summary>Connects the development-only controls to synchronous requests.</summary>
    private void BindGm()
    {
        if (!gmOpen)
            return;

        gmOpen.gameObject.SetActive(true);
        gmOpen.onClick.AddListener(OpenGmItems);
        gmClose.onClick.AddListener(CloseGm);
        gmItems.onClick.AddListener(OpenGmItems);
        gmWallets.onClick.AddListener(OpenGmWallets);
        gmPrevious.onClick.AddListener(PreviousGmPage);
        gmNext.onClick.AddListener(NextGmPage);
        gmSearch.onValueChanged.AddListener(FilterGm);
        for (int i = 0; i < gmAdd.Length; i++)
        {
            int index = i;
            gmAdd[i].onClick.AddListener(() => CreditGm(index));
        }
    }

    /// <summary>Releases listeners owned by the Home widget.</summary>
    private void UnbindGm()
    {
        if (!gmOpen)
            return;

        gmOpen.onClick.RemoveListener(OpenGmItems);
        gmClose.onClick.RemoveListener(CloseGm);
        gmItems.onClick.RemoveListener(OpenGmItems);
        gmWallets.onClick.RemoveListener(OpenGmWallets);
        gmPrevious.onClick.RemoveListener(PreviousGmPage);
        gmNext.onClick.RemoveListener(NextGmPage);
        gmSearch.onValueChanged.RemoveListener(FilterGm);
        foreach (var button in gmAdd)
            button.onClick.RemoveAllListeners();

        HideGm();
    }

    /// <summary>Requests normal world input reconciliation after dismissal.</summary>
    private void CloseGm()
    {
        Send(new ReqHomeGm { close = true });
    }

    /// <summary>Loads the village inventory.</summary>
    private void OpenGmItems()
    {
        Send(new ReqHomeGm());
    }

    /// <summary>Loads personal accounts of recruited heroes.</summary>
    private void OpenGmWallets()
    {
        Send(new ReqHomeGm { wallets = true });
    }

    /// <summary>Restarts paging after a filter change.</summary>
    /// <param name="value">Current filter text.</param>
    private void FilterGm(string value)
    {
        gmPage = 0;
        RefreshGmRows();
    }

    /// <summary>Shows the previous page.</summary>
    private void PreviousGmPage()
    {
        gmPage--;
        RefreshGmRows();
    }

    /// <summary>Shows the next page.</summary>
    private void NextGmPage()
    {
        gmPage++;
        RefreshGmRows();
    }

    /// <summary>Matches a localized name, ID or common resource abbreviation.</summary>
    /// <param name="row">Resource to inspect.</param>
    /// <param name="term">Trimmed search text.</param>
    /// <returns>Whether the row is visible.</returns>
    private bool MatchesGm(HomeGmBalance row, string term)
    {
        if (row.id.ToString().Contains(term) || CommonText.Get(row.nameId).Contains(term))
            return true;

        if (gmPersonal)
            return false;

        var call = Config.Excel.recruitCallSettingConfig[1];
        if (row.id == call.CostItemID)
            return gmAliases[0].Contains(term);

        if (row.id == Config.Excel.exploreSearchConfig[1].TicketID)
            return gmAliases[1].Contains(term);

        return row.id == call.DiamondID && gmAliases[2].Contains(term);
    }

    /// <summary>Projects the current page without creating any runtime controls.</summary>
    private void RefreshGmRows()
    {
        string term = gmSearch.text.Trim();
        gmMatches = gmBalances.Where(row => MatchesGm(row, term)).ToArray();
        int pages = (gmMatches.Length + gmAdd.Length - 1) / gmAdd.Length;
        gmPage = Mathf.Clamp(gmPage, 0, Mathf.Max(0, pages - 1));
        gmPageLabel.text = (pages == 0 ? 0 : gmPage + 1) + " / " + pages;
        gmPrevious.interactable = gmPage > 0;
        gmNext.interactable = gmPage + 1 < pages;
        gmEmpty.SetActive(pages == 0);
        gmInvalid.SetActive(false);
        gmResult.text = string.Empty;
        for (int i = 0; i < gmAdd.Length; i++)
        {
            int index = gmPage * gmAdd.Length + i;
            bool visible = index < gmMatches.Length;
            gmAdd[i].gameObject.SetActive(visible);
            gmNames[i].gameObject.SetActive(visible);
            gmAmounts[i].gameObject.SetActive(visible);
            if (!visible)
                continue;

            var row = gmMatches[index];
            gmNames[i].text = CommonText.Get(row.nameId) + "  #" + row.id;
            gmAmounts[i].text = row.balance.ToString();
        }
    }

    /// <summary>Requests one credit, with the exact displayed identity and balance.</summary>
    /// <param name="index">Visible row index.</param>
    private void CreditGm(int index)
    {
        if (!int.TryParse(gmQuantity.text, out int amount) || amount <= 0)
        {
            gmResult.text = string.Empty;
            gmInvalid.SetActive(true);

            return;
        }

        var row = gmMatches[gmPage * gmAdd.Length + index];
        Send(new ReqHomeGm { wallets = gmPersonal, id = row.id, expected = row.balance, amount = amount });
    }
#endif
}
