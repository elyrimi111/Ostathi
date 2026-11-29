using Microsoft.Maui.Controls;
using Ostathi.ViewModels;

namespace Ostathi;

public partial class SubjectGroupLecturesPage : ContentPage
{
    public SubjectGroupLecturesPage(SubjectGroupLecturesViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    // Refresh lectures list and taken status whenever the page appears.
    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (BindingContext is SubjectGroupLecturesViewModel vm && vm.GroupId > 0 && vm.SubjectId > 0)
        {
            await vm.LoadDataAsync();
        }
    }
}
