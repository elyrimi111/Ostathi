using Microsoft.Maui.Controls;

namespace Ostathi;

public partial class StudentsGroupAssignmentsPage : ContentPage
{
    // Assigns the injected ViewModel directly to BindingContext
    public StudentsGroupAssignmentsPage(StudentsGroupAssignmentsViewModel assignmentsViewModel)
    {
        InitializeComponent();
        BindingContext = assignmentsViewModel;
    }

    // Loads assignments when the page appears
    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (BindingContext is StudentsGroupAssignmentsViewModel viewModel)
        {
            await viewModel.LoadAssignmentsAsync();
        }
    }
}
