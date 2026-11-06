namespace GearInventoryPacking.UI.Components
{
    // A tab's title, white on the selected tab's pill and grey otherwise. The colour is set
    // here rather than with triggers: a trigger's theme colour stops following light/dark
    // changes once the tab has been switched away from and back, which left unselected
    // tabs unreadable after a theme change.
    public class TabLabel : Label
    {
        private const string SelectedColorKey = "TextInverseColor";
        private const string UnselectedColorKey = "TextSecondaryColor";

        public static readonly BindableProperty IsSelectedProperty =
            BindableProperty.Create(nameof(IsSelected), typeof(bool), typeof(TabLabel), false,
                propertyChanged: (bindable, oldValue, newValue) => ((TabLabel)bindable).ShowSelection());

        public bool IsSelected
        {
            get => (bool)GetValue(IsSelectedProperty);
            set => SetValue(IsSelectedProperty, value);
        }

        public TabLabel()
        {
            ShowSelection();
        }

        private void ShowSelection()
        {
            var colorKey = IsSelected ? SelectedColorKey : UnselectedColorKey;
            SetDynamicResource(TextColorProperty, colorKey);
        }
    }
}
