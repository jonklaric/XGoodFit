using Avalonia.Controls;
using Avalonia.Input;

namespace WpfCompat.Input;

/// <summary>Where to move keyboard focus: WPF's <c>System.Windows.Input.FocusNavigationDirection</c>.</summary>
public enum FocusNavigationDirection
{
    /// <summary>The next element in tab order.</summary>
    Next = 0,

    /// <summary>The previous element in tab order.</summary>
    Previous = 1,

    /// <summary>The element to the right.</summary>
    Right = 5,
}

/// <summary>A request to move keyboard focus: WPF's <c>System.Windows.Input.TraversalRequest</c>.</summary>
public class TraversalRequest
{
    /// <summary>Creates a request to move focus in <paramref name="focusNavigationDirection"/>.</summary>
    public TraversalRequest(FocusNavigationDirection focusNavigationDirection)
    {
        FocusNavigationDirection = focusNavigationDirection;
    }

    /// <summary>Where to move focus.</summary>
    public FocusNavigationDirection FocusNavigationDirection { get; }
}

/// <summary>WPF's <c>UIElement.MoveFocus</c>, over Avalonia's keyboard navigation.</summary>
public static class FocusNavigation
{
    /// <summary>
    /// Moves keyboard focus from <paramref name="element"/> to the next element in the request's
    /// direction, as Tab and the arrow keys do.
    /// </summary>
    /// <returns>Whether focus moved.</returns>
    public static bool MoveFocus(this InputElement element, TraversalRequest request)
    {
        if (TopLevel.GetTopLevel(element)?.FocusManager is not { } focusManager)
        {
            return false;
        }
        NavigationDirection direction = request.FocusNavigationDirection switch
        {
            FocusNavigationDirection.Next => NavigationDirection.Next,
            FocusNavigationDirection.Previous => NavigationDirection.Previous,
            _ => NavigationDirection.Right,
        };
        return focusManager.TryMoveFocus(direction, new FindNextElementOptions { FocusedElement = element });
    }
}
