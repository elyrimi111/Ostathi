using Microsoft.Maui.Controls;

namespace Ostathi;

public partial class UpcomingAssignmentsPage : ContentPage
{
    private readonly UpcomingAssignmentsViewModel _viewModel;

    public UpcomingAssignmentsPage()
    {
        InitializeComponent();
        _viewModel = new UpcomingAssignmentsViewModel();
        BindingContext = _viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadUpcomingAssignmentsAsync();
    }
}
