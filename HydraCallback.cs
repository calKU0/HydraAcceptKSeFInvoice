using Hydra;
using HydraAcceptKSeFInvoice.Data;
using HydraAcceptKSeFInvoice.Data.Enums;
using HydraAcceptKSeFInvoice.Repositories;
using HydraAcceptKSeFInvoice.Views;
using HydraDimentionsBoxes.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

[assembly: CallbackAssemblyDescription("Akceptacja dokumentu z KSeF",
"Akceptacja dokumentu z KSeF",
"Krzysztof Kurowski",
"1.0",
"8.0",
"12-03-2026")]


namespace HydraAcceptKSeFInvoice
{
    [SubscribeProcedure((Procedures)Procedures.KSFEdycja, "callback na edycji dokumentu z KSeF")]
    public class HydraCallback : Callback
    {
        private ClaWindow Parent;
        private ClaWindow ButtonParent;
        private ClaWindow Button;

        private ClaWindow QualificationComboBox;
        private ClaWindow DiscardCheckBox;
        private ClaWindow DescriptionTextBox;

        private KSeFRepository _ksefRepository;
        private OperatorRepository _operatorRepository;

        private AcceptationResult _lastResult;

        public override void Init()
        {
            _ksefRepository = new KSeFRepository(Runtime.ActiveRuntime.Repository.Connection.Database);
            _operatorRepository = new OperatorRepository(Runtime.ActiveRuntime.Repository.Connection.Database);

            AddSubscription(true, 0, Events.OpenWindow, new TakeEventDelegate(OnOpenWindow));
            AddSubscription(false, 0, Events.ResizeWindow, new TakeEventDelegate(ChangeWindow));
        }

        public bool OnOpenWindow(Procedures ProcId, int ControlId, Events Event)
        {
            Parent = GetWindow();

            QualificationComboBox = Parent.Children["?cKwalifikacja"];
            DiscardCheckBox = Parent.Children["?KSF:Odrzucony"];
            DescriptionTextBox = Parent.Children["?KSF:Opis"];

            ButtonParent = Parent.AllChildren["?ZlaczZDok"];
            Button = Parent.Children["?Ogolne"].Children.Add(ControlTypes.button);
            Button.Visible = true;
            Button.Enabled = true;

            Button.IconRaw = GetButtonIcon();

            Button.Bounds = new System.Drawing.Rectangle(Convert.ToInt32(ButtonParent.XposRaw), Convert.ToInt32(ButtonParent.YposRaw) - 150, 15, 15);

            AddSubscription(false, Button.Id, Events.Accepted, new TakeEventDelegate(Button_OnAfterMouseDown));


            return true;
        }

        public bool ChangeWindow(Procedures ProcId, int ControlId, Events Event)
        {
            Button.Bounds = new System.Drawing.Rectangle(Convert.ToInt32(ButtonParent.XposRaw), Convert.ToInt32(ButtonParent.YposRaw) - 150, 15, 15);

            return true;
        }
       
        private string GetButtonIcon()
        {
            var acceptationStatus = _ksefRepository.GetAcceptationStatus((int)KSeFDokumenty.KSF_ID);

            switch (acceptationStatus)
            {
                case AcceptationStatus.Accepted:
                    return "//Backup/k/Dodatki/Ikony/green-dot.ico";
                case AcceptationStatus.PartiallyAccepted:
                    return "//Backup/k/Dodatki/Ikony/yellow-dot.ico";
                case AcceptationStatus.NotAccepted:
                    return "//Backup/k/Dodatki/Ikony/red-dot.ico";
                default:
                    return "";
            }
        }

        public bool Button_OnAfterMouseDown(Procedures ProcedureId, int ControlId, Events Event)
        {
            try
            {
                Qualification qualification = (Qualification)int.Parse(QualificationComboBox.SelectedRaw);
                bool rejected = Convert.ToBoolean(int.Parse(DiscardCheckBox.UseRaw));
                string description = DescriptionTextBox.TextRaw;
                int documentId = (int)KSeFDokumenty.KSF_ID;
                int workerId = _operatorRepository.GetWorkerId(Runtime.Config.NumerOperatora);

                var acceptations = _ksefRepository.GetAcceptations(documentId);
                var mainWindow = new MainWindow(documentId, qualification, rejected, workerId, description, acceptations);
                if (mainWindow.ShowDialog() == true)
                {
                    var result = mainWindow.Result;

                    Runtime.WindowController.Change(DiscardCheckBox.Id, Convert.ToInt32(result.IsRejected).ToString());
                    Runtime.WindowController.PostEvent(DiscardCheckBox.Id, Events.Accepted);

                    Runtime.WindowController.Change(QualificationComboBox.Id, result.Qualification.GetDescription());
                    Runtime.WindowController.PostEvent(QualificationComboBox.Id, Events.Accepted);

                    Runtime.WindowController.Change(DescriptionTextBox.Id, result.Description);
                    Runtime.WindowController.PostEvent(DescriptionTextBox.Id, Events.Accepted);

                    _ksefRepository.UpdateAcceptaions(result.AcceptationUpdates.ToList());
                    Button.BackgroundRaw = GetButtonIcon();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Błąd: " + ex.Message);
            }
            Runtime.WindowController.PostEvent(0, Events.FullRefresh);

            return true;
        }

        public override void Cleanup()
        {
        }

        
    }
}
