using Microsoft.Maui.Controls;

namespace Ostathi;

public partial class GroupsSubjectsOverviewPage : ContentPage
{
    private readonly GroupsSubjectsOverviewViewModel _viewModel;

    public GroupsSubjectsOverviewPage(GroupsSubjectsOverviewViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadAsync();
    }
}
