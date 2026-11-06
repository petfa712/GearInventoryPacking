namespace GearInventoryPacking.UI.Components
{
    // Two side-by-side tabs with a sliding pill, in the same look as the Contents/Missing
    // tabs on the location and container pages.
    public partial class TabSwitchView : ContentView
    {
        public static readonly BindableProperty FirstTextProperty =
            BindableProperty.Create(nameof(FirstText), typeof(string), typeof(TabSwitchView), string.Empty);

        public static readonly BindableProperty SecondTextProperty =
            BindableProperty.Create(nameof(SecondText), typeof(string), typeof(TabSwitchView), string.Empty);

        public static readonly BindableProperty IsSecondSelectedProperty =
            BindableProperty.Create(nameof(IsSecondSelected), typeof(bool), typeof(TabSwitchView), false, BindingMode.TwoWay);

        public string FirstText
        {
            get => (string)GetValue(FirstTextProperty);
            set => SetValue(FirstTextProperty, value);
        }

        public string SecondText
        {
            get => (string)GetValue(SecondTextProperty);
            set => SetValue(SecondTextProperty, value);
        }

        public bool IsSecondSelected
        {
            get => (bool)GetValue(IsSecondSelectedProperty);
            set => SetValue(IsSecondSelectedProperty, value);
        }

        public TabSwitchView()
        {
            InitializeComponent();
        }

        private void OnFirstTabTapped(object? sender, TappedEventArgs e) => IsSecondSelected = false;

        private void OnSecondTabTapped(object? sender, TappedEventArgs e) => IsSecondSelected = true;
    }
}
