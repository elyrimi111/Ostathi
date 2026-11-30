using Microsoft.Maui.Controls;
using Ostathi.ViewModels;

namespace Ostathi;

public partial class SubjectGroupStudentsAttendanceView : ContentPage
{
    public SubjectGroupStudentsAttendanceView(SubjectGroupStudentsAttendanceViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    // Refresh attendance summary whenever returning to this view
    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (BindingContext is SubjectGroupStudentsAttendanceViewModel vm && vm.GroupId > 0 && vm.SubjectId > 0)
        {
            await vm.LoadAttendanceDataAsync(vm.GroupId, vm.SubjectId);
        }
    }
}
