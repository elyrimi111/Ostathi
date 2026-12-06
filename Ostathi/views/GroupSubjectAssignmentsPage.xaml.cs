using Microsoft.Maui.Controls;

namespace Ostathi;

/// <summary>
/// ContentPage displaying assignments for a specific group and subject.
/// </summary>
public partial class GroupSubjectAssignmentsPage : ContentPage
{
    // Injects GroupSubjectAssignmentsViewModel and assigns BindingContext
    public GroupSubjectAssignmentsPage(GroupSubjectAssignmentsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    // Loads assignments for the active group subject when the page appears
    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (BindingContext is GroupSubjectAssignmentsViewModel viewModel)
        {
            await viewModel.LoadAsync();
        }
    }
}
