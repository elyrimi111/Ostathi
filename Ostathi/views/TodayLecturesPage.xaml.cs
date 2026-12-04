using Microsoft.Maui.Controls;

namespace Ostathi;

public partial class TodayLecturesPage : ContentPage
{
    private readonly TodayLecturesViewModel _viewModel;

    public TodayLecturesPage()
    {
        InitializeComponent();
        _viewModel = new TodayLecturesViewModel();
        BindingContext = _viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadTodayLecturesAsync();
    }
}
