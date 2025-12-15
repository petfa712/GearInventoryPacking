using Microsoft.Maui.Controls;

namespace GearInventoryPacking.UI.Helpers
{
    public static class ValidationHelper
    {
        public static readonly BindableProperty HasErrorProperty =
            BindableProperty.CreateAttached("HasError", typeof(bool), typeof(ValidationHelper), false);

        public static readonly BindableProperty IsFocusedProperty =
            BindableProperty.CreateAttached("IsFocused", typeof(bool), typeof(ValidationHelper), false);

        public static readonly BindableProperty HasWarningProperty =
            BindableProperty.CreateAttached("HasWarning", typeof(bool), typeof(ValidationHelper), false);

        public static bool GetHasError(BindableObject view) => (bool)view.GetValue(HasErrorProperty);
        public static void SetHasError(BindableObject view, bool value) => view.SetValue(HasErrorProperty, value);

        public static bool GetIsFocused(BindableObject view) => (bool)view.GetValue(IsFocusedProperty);
        public static void SetIsFocused(BindableObject view, bool value) => view.SetValue(IsFocusedProperty, value);

        public static bool GetHasWarning(BindableObject view) => (bool)view.GetValue(HasWarningProperty);

        public static void SetHasWarning(BindableObject view, bool value) => view.SetValue(HasWarningProperty, value);

    }
}