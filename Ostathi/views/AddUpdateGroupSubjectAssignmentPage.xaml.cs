using Microsoft.Maui.Controls;

namespace Ostathi;

/// <summary>
/// Page for creating or editing a GroupSubjectAssignment record.
/// </summary>
public partial class AddUpdateGroupSubjectAssignmentPage : ContentPage
{
    // Injects the ViewModel and assigns it to BindingContext
    public AddUpdateGroupSubjectAssignmentPage(AddUpdateGroupSubjectAssignmentViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
