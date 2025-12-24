using System.Windows.Input;

namespace GearInventoryPacking.UI.Components;

public partial class BackBottomBarView : ContentView
{
    public static readonly BindableProperty BackCommandProperty = BindableProperty.Create(nameof(BackCommand), typeof(ICommand), typeof(DetailBottomBarView));
    public ICommand BackCommand { get => (ICommand)GetValue(BackCommandProperty); set => SetValue(BackCommandProperty, value); }

    public BackBottomBarView()
	{
		InitializeComponent();
        Content.BindingContext = this;
    }
}