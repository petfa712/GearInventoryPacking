namespace GearInventoryPacking.UI.Components
{
    // Builds its content from ContentTemplate the first time IsShown becomes true, so a
    // section that is usually hidden, like a detail page's edit form, costs nothing until
    // it is first needed.
    [ContentProperty(nameof(ContentTemplate))]
    public class DeferredContentView : ContentView
    {
        public static readonly BindableProperty IsShownProperty =
            BindableProperty.Create(nameof(IsShown), typeof(bool), typeof(DeferredContentView), false, propertyChanged: OnIsShownChanged);

        public bool IsShown
        {
            get => (bool)GetValue(IsShownProperty);
            set => SetValue(IsShownProperty, value);
        }

        private DataTemplate? contentTemplate;

        public DataTemplate? ContentTemplate
        {
            get => contentTemplate;
            set
            {
                contentTemplate = value;
                if (IsShown) CreateContentOnFirstShow();
            }
        }

        public DeferredContentView()
        {
            IsVisible = false;
        }

        private static void OnIsShownChanged(BindableObject bindable, object oldValue, object newValue)
        {
            var view = (DeferredContentView)bindable;
            var isShown = (bool)newValue;

            if (isShown) view.CreateContentOnFirstShow();
            view.IsVisible = isShown;
        }

        private void CreateContentOnFirstShow()
        {
            if (Content != null || ContentTemplate == null) return;
            Content = (View)ContentTemplate.CreateContent();
        }
    }
}
