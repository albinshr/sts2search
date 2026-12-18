using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Screens.CardLibrary;

namespace SearchCards;

/// <summary>
/// Adds an "ALL" pool filter button to the card library, cloned from the game's
/// own misc pool filter so it matches the theme. It is only visible in search
/// mode. Visually it is selected whenever no other pool filter is selected.
/// </summary>
internal static class AllPoolFilter
{
    public const string NodeName = "SearchCardsAllPool";

    private static readonly Dictionary<NCardLibrary, NCardPoolFilter> Buttons = new();

    public static void Ensure(NCardLibrary library)
    {
        if (Buttons.ContainsKey(library))
        {
            return;
        }
        try
        {
            NCardPoolFilter misc = Traverse.Create(library).Field<NCardPoolFilter>("_miscPoolFilter").Value;
            if (misc == null)
            {
                Log.Error("[Search] all-pool button: misc filter not found");
                return;
            }
            NCardPoolFilter clone = (NCardPoolFilter)misc.Duplicate();
            clone.Name = NodeName;
            foreach (Godot.Collections.Dictionary connection in clone.GetSignalConnectionList(NCardPoolFilter.SignalName.Toggled))
            {
                clone.Disconnect(NCardPoolFilter.SignalName.Toggled, (Callable)connection["callable"]);
            }
            Restyle(clone);
            Node parent = misc.GetParent();
            parent.AddChild(clone, forceReadableName: false, Node.InternalMode.Disabled);
            parent.MoveChild(clone, misc.GetIndex() + 1);
            clone.IsSelected = false;
            clone.Connect(NCardPoolFilter.SignalName.Toggled, Callable.From<NCardPoolFilter>((NCardPoolFilter _) => OnToggled(library)));
            Buttons[library] = clone;
        }
        catch (Exception ex)
        {
            Log.Error("[Search] all-pool button creation failed: " + ex.Message);
        }
    }

    public static void SetVisible(NCardLibrary library, bool visible)
    {
        if (Buttons.TryGetValue(library, out NCardPoolFilter? clone) && GodotObject.IsInstanceValid(clone))
        {
            clone.Visible = visible;
        }
    }

    /// <summary>
    /// The ALL button shows as selected exactly when no real pool filter is selected.
    /// </summary>
    public static void Refresh(NCardLibrary library)
    {
        if (!Buttons.TryGetValue(library, out NCardPoolFilter? clone) || !GodotObject.IsInstanceValid(clone))
        {
            return;
        }
        Dictionary<NCardPoolFilter, Func<CardModel, bool>> poolFilters = Traverse.Create(library).Field<Dictionary<NCardPoolFilter, Func<CardModel, bool>>>("_poolFilters").Value;
        bool noneSelected = poolFilters.Keys.All((NCardPoolFilter k) => !k.IsSelected);
        if (clone.IsSelected != noneSelected)
        {
            clone.IsSelected = noneSelected;
        }
    }

    private static void OnToggled(NCardLibrary library)
    {
        try
        {
            if (!Buttons.TryGetValue(library, out NCardPoolFilter? clone))
            {
                return;
            }
            if (clone.IsSelected)
            {
                Dictionary<NCardPoolFilter, Func<CardModel, bool>> poolFilters = Traverse.Create(library).Field<Dictionary<NCardPoolFilter, Func<CardModel, bool>>>("_poolFilters").Value;
                foreach (NCardPoolFilter key in poolFilters.Keys)
                {
                    key.IsSelected = false;
                }
            }
            AccessTools.Method(typeof(NCardLibrary), "UpdateCardPoolFilter").Invoke(library, new object[] { clone });
        }
        catch (Exception ex)
        {
            Log.Error("[Search] all-pool toggle failed: " + ex.Message);
        }
    }

    private static void Restyle(NCardPoolFilter clone)
    {
        Control? image = clone.GetNodeOrNull<Control>("Image");
        if (image == null)
        {
            return;
        }
        if (image is TextureRect textureRect)
        {
            Texture2D? icon = LoadSizedIcon(textureRect.Texture?.GetSize());
            if (icon != null)
            {
                textureRect.Texture = icon;
                return;
            }
        }
        else
        {
            TextureRect? child = FindTextureRect(image);
            if (child != null)
            {
                Texture2D? icon = LoadSizedIcon(child.Texture?.GetSize());
                if (icon != null)
                {
                    HideChildren(image, child);
                    child.Texture = icon;
                    child.Visible = true;
                    return;
                }
            }
        }
        HideChildren(image, null);
        Label label = new Label
        {
            Text = "ALL",
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        label.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        label.AddThemeFontSizeOverride("font_size", 22);
        image.AddChild(label, forceReadableName: false, Node.InternalMode.Disabled);
    }

    private static Texture2D? LoadSizedIcon(Vector2? originalSize)
    {
        string[] candidates =
        {
            "res://images/packed/modifiers/character_cards.png",
            "res://images/packed/common_ui/top_bar/top_bar_deck.png",
            "res://images/compressed_ui/back_button_x.png"
        };
        foreach (string path in candidates)
        {
            Resource? resource = ResourceLoader.Load(path);
            Image? image = resource switch
            {
                Image img => img,
                Texture2D texture => texture.GetImage(),
                _ => null
            };
            if (image == null)
            {
                continue;
            }
            Vector2I size = originalSize.HasValue && originalSize.Value.X > 0 && originalSize.Value.Y > 0
                ? (Vector2I)originalSize.Value
                : new Vector2I(56, 56);
            if (image.GetSize() != size)
            {
                image.Resize(size.X, size.Y, Image.Interpolation.Lanczos);
            }
            return ImageTexture.CreateFromImage(image);
        }
        return null;
    }

    private static TextureRect? FindTextureRect(Node node)
    {
        foreach (Node child in node.GetChildren())
        {
            if (child is TextureRect textureRect)
            {
                return textureRect;
            }
            TextureRect? nested = FindTextureRect(child);
            if (nested != null)
            {
                return nested;
            }
        }
        return null;
    }

    private static void HideChildren(Node node, Node? except)
    {
        foreach (Node child in node.GetChildren())
        {
            if (child != except && child is CanvasItem canvasItem)
            {
                canvasItem.Visible = false;
            }
            HideChildren(child, except);
        }
    }
}
