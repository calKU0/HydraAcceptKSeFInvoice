using System;
using System.ComponentModel;

namespace HydraAcceptKSeFInvoice.Data.Enums
{
    public enum Qualification
    {
        [Description("Brak")]
        Brak = 1,
        [Description("Dokument handlowy")]
        Dokument_Handlowy = 2,
        [Description("Dokument VAT")]
        Dokument_VAT = 3,
    }
}
