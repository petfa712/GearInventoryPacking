namespace GearInventoryPacking.UI.Components
{
    public partial class ListEmptyView : ContentView
    {
        public static readonly BindableProperty MessageProperty =
            BindableProperty.Create(nameof(Message), typeof(string), typeof(ListEmptyView), "No items found.");

        public string Message
        {
            get => (string)GetValue(MessageProperty);
            set => SetValue(MessageProperty, value);
        }

        public ListEmptyView()
        {
            InitializeComponent();
            Content.BindingContext = this;
        }
    }
}