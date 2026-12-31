namespace Klyroo.Charts.Maui;

/// <summary>What a drawing asks of the platform, and does nothing without one.</summary>
internal static class PlotPlatform
{
    /// <summary>Lets a drawing receive two fingers.</summary>
    public static void AcceptFingers(this IView view)
    {
#if IOS || MACCATALYST
        if (view.Handler?.PlatformView is UIKit.UIView native) native.MultipleTouchEnabled = true;
#endif
    }

    /// <summary>Keeps the fingers on a drawing they are moving, when a page that scrolls is around it.</summary>
    public static void KeepFingers(this IView view)
    {
#if ANDROID
        if (view.Handler?.PlatformView is Android.Views.View native) native.Parent?.RequestDisallowInterceptTouchEvent(true);
#endif
    }

    /// <summary>Tells a screen reader a message. Does nothing where there is none.</summary>
    public static void Announce(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        try
        {
            SemanticScreenReader.Default.Announce(text);
        }
        catch (NotImplementedException)
        {
            // The plain net11.0 target has no screen reader.
        }
        catch (FeatureNotSupportedException)
        {
            // The platform has no announcement service.
        }
    }
}
