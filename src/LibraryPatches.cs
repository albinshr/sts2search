using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.UI;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Screens.CardLibrary;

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

    private static void Postfix(NCardLibrary __instance)
    {
        try
        {
            if (SearchMode.Active)
            {
                AllPoolFilter.Ensure(__instance);
                AllPoolFilter.SetVisible(__instance, true);
                AllPoolFilter.Refresh(__instance);
            }
            else
            {
                AllPoolFilter.SetVisible(__instance, false);
            }
        }
        catch (Exception ex)
        {
            Log.Error("[Search] all-pool open hook failed: " + ex.Message);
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
            SearchMode.Query = string.Empty;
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

        string query = searchBar.Text.ToLowerInvariant();
        SearchMode.Query = query;
        bool hasSearchText = !string.IsNullOrWhiteSpace(searchBar.Text);
        Func<CardModel, bool> filter = (CardModel card) =>
            activeCostFilter.Any((Func<CardModel, bool> f) => f(card)) &&
            activeRarityFilters.Any((Func<CardModel, bool> f) => f(card)) &&
            activeCardTypeFilter.Any((Func<CardModel, bool> f) => f(card)) &&
            (hasSearchText || poolFilter.Count == 0 || poolFilter.Any((Func<CardModel, bool> f) => f(card))) &&
            TextFilter(card) &&
            multiplayerCardFilter(card);
        Traverse.Create(library).Field("_filter").SetValue(filter);

        Traverse traverse = Traverse.Create(library);
        Task task = isTextInput
            ? traverse.Method("DisplayCardsAfterShortDelay").GetValue<Task>()
            : traverse.Method("DisplayCards").GetValue<Task>();
        TaskHelper.RunSafely(task);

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

    private static T Field<T>(NCardLibrary library, string name)
    {
        return Traverse.Create(library).Field<T>(name).Value;
    }
}

[HarmonyPatch(typeof(NCardLibraryGrid), "FilterCards", new Type[] { typeof(Func<CardModel, bool>), typeof(List<SortingOrders>) })]
internal static class SearchOrderingPatch
{
    private static readonly SortingOrders TitleMatchFirst = (SortingOrders)1000;
    private static readonly Dictionary<string, string> NormalizedTitles = new Dictionary<string, string>();
    private static readonly PropertyInfo? SortingAlgorithmsProperty = typeof(NCardGrid).GetProperty("SortingAlgorithms", BindingFlags.NonPublic | BindingFlags.Instance);

    private static void Prefix(NCardLibraryGrid __instance, ref List<SortingOrders> sortingPriority)
    {
        if (!SearchMode.Active || string.IsNullOrWhiteSpace(SearchMode.Query))
        {
            return;
        }

        try
        {
            if (SortingAlgorithmsProperty?.GetValue(__instance) is not Dictionary<SortingOrders, Func<CardModel, CardModel, int>> algorithms)
            {
                return;
            }

            string query = SearchMode.Query;
            algorithms[TitleMatchFirst] = (CardModel x, CardModel y) => TitleMatches(y, query).CompareTo(TitleMatches(x, query));
            List<SortingOrders> searchPriority = new List<SortingOrders>(sortingPriority.Count + 1) { TitleMatchFirst };
            searchPriority.AddRange(sortingPriority);
            sortingPriority = searchPriority;
        }
        catch (Exception ex)
        {
            Log.Error("[Search] ordering patch failed: " + ex.Message);
        }
    }

    private static bool TitleMatches(CardModel card, string query)
    {
        string rawTitle = card.Title;
        if (!NormalizedTitles.TryGetValue(rawTitle, out string? title))
        {
            title = NSearchBar.Normalize(rawTitle);
            NormalizedTitles[rawTitle] = title;
        }
        return title.Contains(query);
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
            AllPoolFilter.Refresh(__instance);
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
