using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.UI;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Screens.CardLibrary;
using MegaCrit.Sts2.addons.mega_text;

namespace SearchCards;

[HarmonyPatch(typeof(NCardLibrary), "OnSubmenuOpened")]
internal static class CardLibraryOpenedPatch
{
    private static void Prefix()
    {
        try
        {
            SearchMode.Active = SearchMode.Pending;
            SearchMode.Pending = false;
        }
        catch (Exception ex)
        {
            Log.Error("[Search] card library open patch failed: " + ex.Message);
        }
    }

}

[HarmonyPatch(typeof(NCardLibrary), "OnSubmenuClosed")]
internal static class CardLibraryClosedPatch
{
    private static void Postfix()
    {
        try
        {
            SearchMode.Active = false;
            UpdateFilterPatch.CancelPendingDisplay();
        }
        catch (Exception ex)
        {
            Log.Error("[Search] card library close patch failed: " + ex.Message);
        }
    }
}

[HarmonyPatch(typeof(NCardLibraryGrid), "GetCardVisibility")]
internal static class CardVisibilityPatch
{
    private static void Postfix(ref ModelVisibility __result)
    {
        try
        {
            if (SearchMode.Active)
            {
                __result = ModelVisibility.Visible;
            }
        }
        catch (Exception ex)
        {
            Log.Error("[Search] card visibility patch failed: " + ex.Message);
        }
    }
}

[HarmonyPatch(typeof(NCardLibrary), "UpdateFilter")]
internal static class UpdateFilterPatch
{
    private static int RankedDisplayGeneration;

    private static bool Prefix(NCardLibrary __instance, bool isTextInput)
    {
        if (!SearchMode.Active)
        {
            return true;
        }

        try
        {
            UpdateSearchFilter(__instance, isTextInput);
            return false;
        }
        catch (Exception ex)
        {
            Log.Error("[Search] filter patch failed: " + ex.Message);
            return true;
        }
    }

    private static void UpdateSearchFilter(NCardLibrary library, bool isTextInput)
    {
        NSearchBar searchBar = Field<NSearchBar>(library, "_searchBar");
        NLibraryStatTickbox viewMultiplayerCards = Field<NLibraryStatTickbox>(library, "_viewMultiplayerCards");
        NLibraryStatTickbox viewUpgrades = Field<NLibraryStatTickbox>(library, "_viewUpgrades");
        Dictionary<NCardPoolFilter, Func<CardModel, bool>> poolFilters = Field<Dictionary<NCardPoolFilter, Func<CardModel, bool>>>(library, "_poolFilters");
        Dictionary<NCardTypeTickbox, Func<CardModel, bool>> cardTypeFilters = Field<Dictionary<NCardTypeTickbox, Func<CardModel, bool>>>(library, "_cardTypeFilters");
        Dictionary<NCardRarityTickbox, Func<CardModel, bool>> rarityFilters = Field<Dictionary<NCardRarityTickbox, Func<CardModel, bool>>>(library, "_rarityFilters");
        Dictionary<NCardCostTickbox, Func<CardModel, bool>> costFilters = Field<Dictionary<NCardCostTickbox, Func<CardModel, bool>>>(library, "_costFilters");
        Dictionary<string, Func<CardModel, bool>> specialSearchbarKeywords = Field<Dictionary<string, Func<CardModel, bool>>>(library, "_specialSearchbarKeywords");

        List<Func<CardModel, bool>> activeRarityFilters = new List<Func<CardModel, bool>>();
        foreach (KeyValuePair<NCardRarityTickbox, Func<CardModel, bool>> rarityFilter in rarityFilters)
        {
            if (rarityFilter.Key.IsTicked)
            {
                activeRarityFilters.Add(rarityFilter.Value);
            }
        }
        if (activeRarityFilters.Count == 0)
        {
            activeRarityFilters.Add((CardModel _) => true);
        }

        List<Func<CardModel, bool>> activeCardTypeFilter = new List<Func<CardModel, bool>>();
        foreach (KeyValuePair<NCardTypeTickbox, Func<CardModel, bool>> cardTypeFilter in cardTypeFilters)
        {
            if (cardTypeFilter.Key.IsTicked)
            {
                activeCardTypeFilter.Add(cardTypeFilter.Value);
            }
        }
        if (activeCardTypeFilter.Count == 0)
        {
            activeCardTypeFilter.Add((CardModel _) => true);
        }

        List<Func<CardModel, bool>> poolFilter = new List<Func<CardModel, bool>>();
        foreach (KeyValuePair<NCardPoolFilter, Func<CardModel, bool>> selectedPoolFilter in poolFilters)
        {
            if (selectedPoolFilter.Key.IsSelected)
            {
                poolFilter.Add(selectedPoolFilter.Value);
            }
        }

        List<Func<CardModel, bool>> activeCostFilter = new List<Func<CardModel, bool>>();
        foreach (KeyValuePair<NCardCostTickbox, Func<CardModel, bool>> costFilter in costFilters)
        {
            if (costFilter.Key.IsTicked)
            {
                activeCostFilter.Add(costFilter.Value);
            }
        }
        if (activeCostFilter.Count == 0)
        {
            activeCostFilter.Add((CardModel _) => true);
        }

        Func<CardModel, bool> multiplayerCardFilter = (CardModel c) => true;
        if (!viewMultiplayerCards.IsTicked)
        {
            multiplayerCardFilter = (CardModel c) => c.MultiplayerConstraint != CardMultiplayerConstraint.MultiplayerOnly;
        }

        string query = NSearchBar.Normalize(searchBar.Text);
        bool hasSearchText = !string.IsNullOrWhiteSpace(searchBar.Text);
        Func<CardModel, bool> filter = (CardModel card) =>
            activeCostFilter.Any((Func<CardModel, bool> f) => f(card)) &&
            activeRarityFilters.Any((Func<CardModel, bool> f) => f(card)) &&
            activeCardTypeFilter.Any((Func<CardModel, bool> f) => f(card)) &&
            (hasSearchText || poolFilter.Count == 0 || poolFilter.Any((Func<CardModel, bool> f) => f(card))) &&
            TextFilter(card) &&
            multiplayerCardFilter(card);
        Traverse.Create(library).Field("_filter").SetValue(filter);

        NCardLibraryGrid grid = Field<NCardLibraryGrid>(library, "_grid");
        List<SortingOrders> sortingPriority = Field<List<SortingOrders>>(library, "_sortingPriority");
        if (isTextInput)
        {
            int generation = ++RankedDisplayGeneration;
            TaskHelper.RunSafely(DisplayRankedCardsAfterShortDelay(library, grid, filter, query, sortingPriority, generation));
        }
        else
        {
            RankedDisplayGeneration++;
            DisplayRankedCards(library, grid, filter, query, sortingPriority);
        }

        bool TextFilter(CardModel card)
        {
            if (string.IsNullOrWhiteSpace(searchBar.Text))
            {
                return true;
            }

            string title = card.Title;
            string text;
            if (viewUpgrades.IsTicked && card.IsUpgradable)
            {
                CardModel upgraded = (CardModel)card.MutableClone();
                upgraded.UpgradeInternal();
                upgraded.UpdateDynamicVarPreview(CardPreviewMode.Upgrade, null, card.DynamicVars);
                text = upgraded.GetDescriptionForUpgradePreview().StripBbCode();
            }
            else
            {
                text = card.GetDescriptionForPile(PileType.None).StripBbCode();
            }

            string searchableText = NSearchBar.Normalize(string.Join(" ", title, NSearchBar.RemoveHtmlTags(text)));
            if (specialSearchbarKeywords.TryGetValue(query, out Func<CardModel, bool>? keywordFilter))
            {
                if (!keywordFilter(card))
                {
                    return searchableText.Contains(query);
                }
                return true;
            }
            return searchableText.Contains(query);
        }
    }

    internal static void CancelPendingDisplay()
    {
        RankedDisplayGeneration++;
    }

    private static async Task DisplayRankedCardsAfterShortDelay(NCardLibrary library, NCardLibraryGrid grid, Func<CardModel, bool> filter, string query, List<SortingOrders> sortingPriority, int generation)
    {
        try
        {
            if (!grid.IsAnimatingOut)
            {
                _ = TaskHelper.RunSafely(grid.AnimateOut());
            }
            await Task.Delay(250);
            if (generation == RankedDisplayGeneration && SearchMode.Active)
            {
                DisplayRankedCards(library, grid, filter, query, sortingPriority);
            }
        }
        catch (Exception ex)
        {
            Log.Error("[Search] delayed display failed: " + ex.Message);
        }
    }

    private static void DisplayRankedCards(NCardLibrary library, NCardLibraryGrid grid, Func<CardModel, bool> filter, string query, List<SortingOrders> sortingPriority)
    {
        List<CardModel> allCards = Traverse.Create(grid).Field<List<CardModel>>("_allCards").Value;
        List<CardModel> cards = allCards.Where(filter).ToList();
        cards.Sort((CardModel x, CardModel y) => CompareGameSort(x, y, sortingPriority));
        if (query.Length > 0)
        {
            cards = cards.OrderBy((CardModel card) => TitleMatches(card, query) ? 0 : 1).ToList();
        }
        grid.SetCards(cards, PileType.None, new List<SortingOrders> { SortingOrders.Ascending }, Task.CompletedTask);
        UpdateCardCount(library, cards.Count);
    }

    private static bool TitleMatches(CardModel card, string query)
    {
        return NSearchBar.Normalize(card.Title).Contains(query);
    }

    private static int CompareGameSort(CardModel x, CardModel y, List<SortingOrders> sortingPriority)
    {
        foreach (SortingOrders order in sortingPriority)
        {
            int result = order switch
            {
                SortingOrders.RarityAscending => RaritySortValue(x).CompareTo(RaritySortValue(y)),
                SortingOrders.RarityDescending => -RaritySortValue(x).CompareTo(RaritySortValue(y)),
                SortingOrders.CostAscending => x.EnergyCost.GetResolved().CompareTo(y.EnergyCost.GetResolved()),
                SortingOrders.CostDescending => -x.EnergyCost.GetResolved().CompareTo(y.EnergyCost.GetResolved()),
                SortingOrders.TypeAscending => x.Type.CompareTo(y.Type),
                SortingOrders.TypeDescending => -x.Type.CompareTo(y.Type),
                SortingOrders.AlphabetAscending => CompareTitles(x, y),
                SortingOrders.AlphabetDescending => -CompareTitles(x, y),
                _ => 0
            };
            if (result != 0)
            {
                return result;
            }
        }
        return x.Id.CompareTo(y.Id);
    }

    private static int CompareTitles(CardModel x, CardModel y)
    {
        return string.Compare(x.Title, y.Title, LocManager.Instance.CultureInfo, CompareOptions.None);
    }

    private static int RaritySortValue(CardModel card)
    {
        if (card.Rarity <= CardRarity.Ancient)
        {
            return (int)card.Rarity;
        }
        return card.Rarity switch
        {
            CardRarity.Status => 6,
            CardRarity.Curse => 7,
            CardRarity.Event => 8,
            CardRarity.Quest => 9,
            CardRarity.Token => 10,
            _ => 10
        };
    }

    private static void UpdateCardCount(NCardLibrary library, int count)
    {
        LocString cardCountLocString = Field<LocString>(library, "_cardCountLocString");
        MegaRichTextLabel cardCountLabel = Field<MegaRichTextLabel>(library, "_cardCountLabel");
        MegaRichTextLabel noResultsLabel = Field<MegaRichTextLabel>(library, "_noResultsLabel");
        cardCountLocString.Add("Amount", count);
        cardCountLabel.Text = "[center]" + cardCountLocString.GetFormattedText() + "[/center]";
        noResultsLabel.Visible = count == 0;
    }

    private static T Field<T>(NCardLibrary library, string name)
    {
        return Traverse.Create(library).Field<T>(name).Value;
    }
}

[HarmonyPatch(typeof(NCardLibrary), "UpdateCardPoolFilter")]
internal static class UpdateCardPoolFilterPatch
{
    private static bool Prefix(NCardLibrary __instance, NCardPoolFilter filter)
    {
        if (!SearchMode.Active)
        {
            return true;
        }

        try
        {
            Dictionary<NCardPoolFilter, Func<CardModel, bool>> poolFilters = Traverse.Create(__instance).Field<Dictionary<NCardPoolFilter, Func<CardModel, bool>>>("_poolFilters").Value;
            if (filter.IsSelected)
            {
                foreach (NCardPoolFilter key in poolFilters.Keys)
                {
                    if (key != filter)
                    {
                        key.IsSelected = false;
                    }
                }
            }
            Dictionary<NCardRarityTickbox, Func<CardModel, bool>> rarityFilters = Traverse.Create(__instance).Field<Dictionary<NCardRarityTickbox, Func<CardModel, bool>>>("_rarityFilters").Value;
            foreach (NCardRarityTickbox key in rarityFilters.Keys)
            {
                key.Enable();
            }
            AccessTools.Method(typeof(NCardLibrary), "UpdateFilter").Invoke(__instance, new object[] { false });
            return false;
        }
        catch (Exception ex)
        {
            Log.Error("[Search] pool filter patch failed: " + ex.Message);
            return true;
        }
    }
}

[HarmonyPatch(typeof(NCardLibrary), "ShowCardDetail")]
internal static class ShowCardDetailPatch
{
    private static bool Prefix(NCardLibrary __instance, NCardHolder holder)
    {
        if (!SearchMode.Active)
        {
            return true;
        }

        try
        {
            CardModel? card = holder.CardModel;
            if (card == null)
            {
                return false;
            }

            NCardLibraryGrid grid = Traverse.Create(__instance).Field<NCardLibraryGrid>("_grid").Value;
            NLibraryStatTickbox viewUpgrades = Traverse.Create(__instance).Field<NLibraryStatTickbox>("_viewUpgrades").Value;
            Traverse.Create(__instance).Field("_lastHoveredControl").SetValue(holder);
            List<CardModel> cards = grid.VisibleCards.ToList();
            int index = cards.IndexOf(card);
            if (index >= 0)
            {
                NGame.Instance?.GetInspectCardScreen().Open(cards, index, viewUpgrades.IsTicked);
            }
            return false;
        }
        catch (Exception ex)
        {
            Log.Error("[Search] card detail patch failed: " + ex.Message);
            return true;
        }
    }
}
