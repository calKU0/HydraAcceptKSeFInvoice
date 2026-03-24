using HydraAcceptKSeFInvoice.Data.Enums;
using System.Collections.Generic;

namespace HydraAcceptKSeFInvoice.Data
{
    public class AcceptationResult
    {
        public int DocumentId { get; set; }

        public int WorkerId { get; set; }

        public Qualification Qualification { get; set; }
        public string Description { get; set; }

        public bool IsRejected { get; set; }

        public bool IsAccepted { get; set; }

        public IList<AcceptationUpdate> AcceptationUpdates { get; set; }
    }

    public class AcceptationUpdate
    {
        public int AcceptationId { get; set; }

        public bool Accepted { get; set; }

        public int AcceptingWorker { get; set; }
    }
}
