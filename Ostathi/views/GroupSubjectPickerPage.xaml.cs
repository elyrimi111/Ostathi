using Microsoft.Maui.Controls;

namespace Ostathi;

public partial class GroupSubjectPickerPage : ContentPage
{
    public GroupSubjectPickerPage()
    {
        InitializeComponent();
        BindingContext = new GroupSubjectPickerViewModel();
    }

    public GroupSubjectPickerPage(GroupSubjectPickerViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is GroupSubjectPickerViewModel vm)
        {
            await vm.LoadGroupSubjectsAsync();
        }
    }
}
