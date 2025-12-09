using Microsoft.Maui.Controls;

namespace GearInventoryPacking.UI.GUIServices
{
    public static class ValidationHelper
    {
        public static readonly BindableProperty HasErrorProperty =
            BindableProperty.CreateAttached("HasError", typeof(bool), typeof(ValidationHelper), false);

        public static readonly BindableProperty IsFocusedProperty =
            BindableProperty.CreateAttached("IsFocused", typeof(bool), typeof(ValidationHelper), false);

        public static bool GetHasError(BindableObject view) => (bool)view.GetValue(HasErrorProperty);
        public static void SetHasError(BindableObject view, bool value) => view.SetValue(HasErrorProperty, value);

        public static bool GetIsFocused(BindableObject view) => (bool)view.GetValue(IsFocusedProperty);
        public static void SetIsFocused(BindableObject view, bool value) => view.SetValue(IsFocusedProperty, value);

    }
}