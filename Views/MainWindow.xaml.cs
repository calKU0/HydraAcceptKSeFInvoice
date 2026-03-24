using HydraAcceptKSeFInvoice.Data;
using HydraAcceptKSeFInvoice.Data.Enums;
using HydraAcceptKSeFInvoice.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;


namespace HydraAcceptKSeFInvoice.Views
{
    public partial class MainWindow : Window
    {
        private readonly MainWindowViewModel _viewModel;

        public AcceptationResult Result { get; private set; }

        public MainWindow(int ksefDocumentId, Qualification qualification, bool rejected, int workerId, string description, IList<Acceptation> acceptations)
        {
            InitializeComponent();
            _viewModel = new MainWindowViewModel(ksefDocumentId, qualification, rejected, workerId, description, acceptations);
            DataContext = _viewModel;
        }

        private void OnSave(object sender, RoutedEventArgs e)
        {
            if (!_viewModel.IsValid())
            {
                MessageBox.Show("Uzupełnij opis.", "Brak danych", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Result = _viewModel.ToResult();
            Result.IsRejected = false;
            Result.IsAccepted = true;
            DialogResult = true;
        }

        private void OnSaveWithoutAcceptation(object sender, RoutedEventArgs e)
        {
            if (!_viewModel.IsValid())
            {
                MessageBox.Show("Uzupełnij opis.", "Brak danych", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var saveWithoutAcceptationConfirmation = MessageBox.Show(
                "Czy na pewno chcesz zapisać bez akceptacji?",
                "Potwierdzenie",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (saveWithoutAcceptationConfirmation != MessageBoxResult.Yes)
            {
                return;
            }

            Result = _viewModel.ToResult();
            Result.IsRejected = false;
            Result.IsAccepted = false;
            Result.AcceptationUpdates = new List<AcceptationUpdate>();
            DialogResult = true;
        }

        private void OnReject(object sender, RoutedEventArgs e)
        {
            var rejectConfirmation = MessageBox.Show(
                "Czy na pewno chcesz odrzucić dokument?",
                "Potwierdzenie",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (rejectConfirmation != MessageBoxResult.Yes)
            {
                return;
            }

            foreach (var row in _viewModel.Acceptations)
            {
                if (row.CanAccept)
                    row.IsAccepted = false;
            }
            Result = _viewModel.ToResult();
            Result.IsRejected = true;
            DialogResult = true;
        }

        private void OnCancel(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        private sealed class MainWindowViewModel : INotifyPropertyChanged, IDataErrorInfo
        {
            private Qualification _selectedQualification;
            private bool _isAccepted;
            private string _description;

            public MainWindowViewModel(int documentId, Qualification qualification, bool rejected, int workerId, string description, IList<Acceptation> acceptations)
            {
                DocumentId = documentId;
                WorkerId = workerId;
                Description = description;
                Qualifications = Enum.GetValues(typeof(Qualification)).Cast<Qualification>().ToList();
                SelectedQualification = qualification;
                IsAccepted = !rejected;
                Acceptations = new ObservableCollection<AcceptationRowViewModel>(CreateAcceptationRows(acceptations));
            }

            public int DocumentId { get; }

            public int WorkerId { get; }

            public IList<Qualification> Qualifications { get; }

            public ObservableCollection<AcceptationRowViewModel> Acceptations { get; }

            public bool HasAcceptations => Acceptations != null && Acceptations.Count > 0;

            public bool CanEditForm
            {
                get
                {
                    if (Acceptations == null || Acceptations.Count == 0)
                        return true;
                    // Blokuj edycję jeśli aktualny pracownik nie jest przypisany do żadnej akceptacji
                    return Acceptations.Any(row => row.WorkerNumber == WorkerId);
                }
            }

            public Qualification SelectedQualification
            {
                get => _selectedQualification;
                set
                {
                    if (_selectedQualification == value)
                    {
                        return;
                    }

                    _selectedQualification = value;
                    OnPropertyChanged(nameof(SelectedQualification));
                    OnPropertyChanged(nameof(IsQualificationSelected));
                    OnPropertyChanged(nameof(IsVatQualification));
                }
            }

            public bool IsQualificationSelected => SelectedQualification != Qualification.Brak;

            public bool IsVatQualification => SelectedQualification == Qualification.Dokument_VAT;

            public bool IsRejected => !IsAccepted;

            public bool IsAccepted
            {
                get => _isAccepted;
                set
                {
                    if (_isAccepted == value)
                        return;
                    _isAccepted = value;
                    OnPropertyChanged(nameof(IsAccepted));
                    OnPropertyChanged(nameof(IsRejected));
                    OnPropertyChanged(nameof(StatusText));
                }
            }

            public string StatusText => IsAccepted ? "Akceptacja" : "Odrzucenie";

            public string Description
            {
                get => _description;
                set
                {
                    if (_description == value)
                    {
                        return;
                    }

                    _description = value;
                    OnPropertyChanged(nameof(Description));
                }
            }

            public string Error => null;

            public string this[string columnName]
            {
                get
                {
                    switch (columnName)
                    {
                        case nameof(SelectedQualification):
                            return SelectedQualification == Qualification.Brak
                                ? "Wybierz kwalifikację."
                                : null;
                        case nameof(Description):
                            return IsVatQualification && string.IsNullOrWhiteSpace(Description)
                                ? "Opis jest wymagany dla dokumentu VAT."
                                : null;
                        default:
                            return null;
                    }
                }
            }

            public bool IsValid()
            {
                if (!string.IsNullOrWhiteSpace(this[nameof(SelectedQualification)]))
                {
                    return false;
                }

                return string.IsNullOrWhiteSpace(this[nameof(Description)]);
            }

            public AcceptationResult ToResult()
            {
                return new AcceptationResult
                {
                    Qualification = SelectedQualification,
                    Description = Description,
                    IsRejected = IsRejected,
                    IsAccepted = IsAccepted,
                    WorkerId = WorkerId,
                    DocumentId = DocumentId,
                    AcceptationUpdates = Acceptations
                        .Where(row => row.CanAccept && row.IsAccepted && !row.WasAccepted)
                        .Select(row => new AcceptationUpdate
                        {
                            AcceptationId = row.Id,
                            Accepted = true,
                            AcceptingWorker = WorkerId
                        })
                        .ToList()
                };
            }

            private IEnumerable<AcceptationRowViewModel> CreateAcceptationRows(IList<Acceptation> acceptations)
            {
                if (acceptations == null || acceptations.Count == 0)
                {
                    return Enumerable.Empty<AcceptationRowViewModel>();
                }

                var requiredAcceptations = acceptations
                    .Where(row => row.AcceptationRequired)
                    .ToList();

                if (requiredAcceptations.Count == 0)
                {
                    return Enumerable.Empty<AcceptationRowViewModel>();
                }

                var currentHierarchy = acceptations
                    .Where(row => row.WorkerNumber == WorkerId)
                    .Select(row => row.Hierarchy)
                    .DefaultIfEmpty(int.MinValue)
                    .Min();

                return requiredAcceptations.Select(row => new AcceptationRowViewModel
                {
                    Id = row.Id,
                    WorkerNumber = row.WorkerNumber,
                    WorkerName = row.WorkerName ?? string.Empty,
                    Hierarchy = row.Hierarchy,
                    AcceptingWorker = row.AcceptingWorker,
                    AcceptingWorkerName = row.AcceptingWorkerName ?? string.Empty,
                    AcceptationDate = row.AcceptationDate,
                    WasAccepted = row.Accepted,
                    IsAccepted = row.Accepted,
                    CanAccept = !row.Accepted && (row.WorkerNumber == WorkerId || row.Hierarchy < currentHierarchy)
                });
            }

            public event PropertyChangedEventHandler PropertyChanged;

            private void OnPropertyChanged(string propertyName)
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
            }

        internal sealed class AcceptationRowViewModel : INotifyPropertyChanged
        {
            private bool _isAccepted;

            public int Id { get; set; }

            public int WorkerNumber { get; set; }
            public string WorkerName { get; set; }

            public int Hierarchy { get; set; }

            public int? AcceptingWorker { get; set; }
            public string AcceptingWorkerName { get; set; }

            public DateTime? AcceptationDate { get; set; }

            public bool WasAccepted { get; set; }

            public bool CanAccept { get; set; }

                public bool IsAccepted
            {
                get => _isAccepted;
                set
                {
                    if (_isAccepted == value)
                    {
                        return;
                    }

                    _isAccepted = value;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsAccepted)));
                }
            }

            public event PropertyChangedEventHandler PropertyChanged;
        }
        }
    }
}
