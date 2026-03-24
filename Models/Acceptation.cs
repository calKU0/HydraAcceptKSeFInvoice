using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HydraAcceptKSeFInvoice.Models
{
    public class Acceptation
    {
        public int Id { get; set; }
        public int KSeFId { get; set; }
        public bool AcceptationRequired { get; set; }
        public int Hierarchy { get; set; }
        public int WorkerNumber { get; set; }
        public bool Accepted { get; set; }
        public int? AcceptingWorker { get; set; }
        public DateTime? AcceptationDate { get; set; }
        public string WorkerName { get; set; }
        public string AcceptingWorkerName { get; set; }
    }
}
