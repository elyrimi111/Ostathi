using Microsoft.Maui.Controls;
using Ostathi.ViewModels;

namespace Ostathi;

public partial class LectureDetailsPage : ContentPage
{
    public LectureDetailsPage(LectureDetailsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    // Refresh lecture details and student attendance when returning to the page.
    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (BindingContext is LectureDetailsViewModel vm && vm.LectureId > 0)
        {
            await vm.LoadLectureDetailsAsync();
        }
    }
}
