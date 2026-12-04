using System;
using Microsoft.Maui.Controls;

namespace Ostathi;

public partial class AuditLogPage : ContentPage
{
    public AuditLogPage(AuditLogViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (BindingContext is AuditLogViewModel viewModel)
        {
            await viewModel.LoadAuditLogsAsync();
        }
    }
}
