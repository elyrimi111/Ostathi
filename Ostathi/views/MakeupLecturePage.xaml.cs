using Microsoft.Maui.Controls;

namespace Ostathi;

public partial class MakeupLecturePage : ContentPage
{
    public MakeupLecturePage(MakeupLectureViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    public MakeupLecturePage()
        : this(new MakeupLectureViewModel())
    {
    }
}
