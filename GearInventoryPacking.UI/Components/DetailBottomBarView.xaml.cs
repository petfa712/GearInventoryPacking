using System.Windows.Input;

namespace GearInventoryPacking.UI.Components;
public partial class DetailBottomBarView : ContentView
{
    public static readonly BindableProperty IsEditingProperty = BindableProperty.Create(nameof(IsEditing), typeof(bool), typeof(DetailBottomBarView), false);
    public static readonly BindableProperty CanSaveProperty = BindableProperty.Create(nameof(CanSave), typeof(bool), typeof(DetailBottomBarView), true);

    public static readonly BindableProperty BackCommandProperty = BindableProperty.Create(nameof(BackCommand), typeof(ICommand), typeof(DetailBottomBarView));
    public static readonly BindableProperty MoveCommandProperty = BindableProperty.Create(nameof(MoveCommand), typeof(ICommand), typeof(DetailBottomBarView));
    public static readonly BindableProperty EditCommandProperty = BindableProperty.Create(nameof(EditCommand), typeof(ICommand), typeof(DetailBottomBarView));
    public static readonly BindableProperty CancelEditCommandProperty = BindableProperty.Create(nameof(CancelEditCommand), typeof(ICommand), typeof(DetailBottomBarView));
    public static readonly BindableProperty SaveCommandProperty = BindableProperty.Create(nameof(SaveCommand), typeof(ICommand), typeof(DetailBottomBarView));
    public static readonly BindableProperty IsMoveVisibleProperty = BindableProperty.Create(nameof(IsMoveVisible), typeof(bool), typeof(DetailBottomBarView), true);

    public bool IsMoveVisible { get => (bool)GetValue(IsMoveVisibleProperty); set => SetValue(IsMoveVisibleProperty, value); }
    public bool IsEditing { get => (bool)GetValue(IsEditingProperty); set => SetValue(IsEditingProperty, value); }
    public bool CanSave { get => (bool)GetValue(CanSaveProperty); set => SetValue(CanSaveProperty, value); }

    // ... Add getters/setters for Commands ...
    public ICommand BackCommand { get => (ICommand)GetValue(BackCommandProperty); set => SetValue(BackCommandProperty, value); }
    public ICommand MoveCommand { get => (ICommand)GetValue(MoveCommandProperty); set => SetValue(MoveCommandProperty, value); }
    public ICommand EditCommand { get => (ICommand)GetValue(EditCommandProperty); set => SetValue(EditCommandProperty, value); }
    public ICommand CancelEditCommand { get => (ICommand)GetValue(CancelEditCommandProperty); set => SetValue(CancelEditCommandProperty, value); }
    public ICommand SaveCommand { get => (ICommand)GetValue(SaveCommandProperty); set => SetValue(SaveCommandProperty, value); }

    public DetailBottomBarView()
    {
        InitializeComponent();
        Content.BindingContext = this;
    }
}