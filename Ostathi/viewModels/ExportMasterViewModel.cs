using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using Microsoft.Maui.Controls;

namespace Ostathi;

[QueryProperty(nameof(GroupId), "GroupId")]
[QueryProperty(nameof(GroupSubjectId), "GroupSubjectId")]
public partial class ExportMasterViewModel : ObservableObject
{
    private readonly AppDbContext _context;
    private readonly ExportService _exportService;

    [ObservableProperty]
    private int _groupId;

    [ObservableProperty]
    private int _groupSubjectId;

    [ObservableProperty]
    private Group? _currentGroup;

    public ICommand ClosePageCommand { get; }
    public ICommand ExportMasterExcelCommand { get; }
    public ICommand ExportPdfCommand { get; }

    public ExportMasterViewModel()
        : this(CurrentSession.Instance.DbContext ?? new AppDbContext())
    {
    }

    public ExportMasterViewModel(AppDbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _exportService = new ExportService(_context);

        ClosePageCommand = new AsyncRelayCommand(ClosePageAsync);
        ExportMasterExcelCommand = new AsyncRelayCommand(ExportMasterExcelAsync);
        ExportPdfCommand = new AsyncRelayCommand(ExportPdfAsync);
    }

    partial void OnGroupIdChanged(int value)
    {
        if (value > 0)
        {
            _ = LoadGroupDetailsAsync(value);
        }
    }

    partial void OnGroupSubjectIdChanged(int value)
    {
        if (value > 0 && GroupId <= 0)
        {
            _ = ResolveGroupFromGroupSubjectAsync(value);
        }
    }

    private async Task ResolveGroupFromGroupSubjectAsync(int groupSubjectId)
    {
        var groupSubject = await _context.GroupSubjects
            .AsNoTracking()
            .FirstOrDefaultAsync(gs => gs.Id == groupSubjectId);

        if (groupSubject != null && groupSubject.GroupId > 0)
        {
            GroupId = groupSubject.GroupId;
        }
    }

    private async Task LoadGroupDetailsAsync(int id)
    {
        CurrentGroup = await _context.Groups
            .AsNoTracking()
            .FirstOrDefaultAsync(g => g.Id == id);
    }

    private async Task<int> ResolveSubjectIdAsync()
    {
        if (GroupSubjectId > 0)
        {
            var groupSubject = await _context.GroupSubjects
                .AsNoTracking()
                .FirstOrDefaultAsync(gs => gs.Id == GroupSubjectId);

            if (groupSubject != null)
            {
                if (GroupId <= 0 && groupSubject.GroupId > 0)
                {
                    GroupId = groupSubject.GroupId;
                }

                if (groupSubject.SubjectId > 0)
                {
                    return groupSubject.SubjectId;
                }
            }
        }

        if (GroupId > 0)
        {
            var fallbackGroupSubject = await _context.GroupSubjects
                .AsNoTracking()
                .OrderBy(gs => gs.Id)
                .FirstOrDefaultAsync(gs => gs.GroupId == GroupId && gs.Status != "Archived");

            if (fallbackGroupSubject != null)
            {
                return fallbackGroupSubject.SubjectId;
            }
        }

        return 0;
    }

    private async Task ClosePageAsync()
    {
        if (Shell.Current != null)
        {
            await Shell.Current.GoToAsync("..");
        }
    }

    private async Task ExportMasterExcelAsync()
    {
        if (GroupId <= 0 && GroupSubjectId <= 0)
        {
            if (Shell.Current != null)
            {
                await Shell.Current.DisplayAlert("تنبيه", "لم يتم تحديد المجموعة المستهدفة", "موافق");
            }
            return;
        }

        int subjectId = await ResolveSubjectIdAsync();
        await _exportService.ExportToExcelAsync(GroupId, subjectId);
    }

    private async Task ExportPdfAsync()
    {
        if (GroupId <= 0 && GroupSubjectId <= 0)
        {
            if (Shell.Current != null)
            {
                await Shell.Current.DisplayAlert("تنبيه", "لم يتم تحديد المجموعة المستهدفة", "موافق");
            }
            return;
        }

        int subjectId = await ResolveSubjectIdAsync();
        await _exportService.ExportToPdfAsync(GroupId, subjectId);
    }
}
