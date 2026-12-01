using Microsoft.Maui.Controls;

namespace Ostathi;

public partial class SubjectGroupGradesOverviewPage : ContentPage
{
    private readonly SubjectGroupGradesOverviewViewModel _viewModel;

    public SubjectGroupGradesOverviewPage(SubjectGroupGradesOverviewViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = _viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (_viewModel.GroupId > 0)
        {
            await _viewModel.LoadDataAsync();
        }
    }
}
