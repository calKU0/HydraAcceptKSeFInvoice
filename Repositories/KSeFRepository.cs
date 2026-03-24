using HydraAcceptKSeFInvoice.Data;
using HydraAcceptKSeFInvoice.Data.Enums;
using HydraAcceptKSeFInvoice.Models;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;

namespace HydraDimentionsBoxes.Data
{
    public class KSeFRepository
    {
        private readonly string _connectionString;

        public KSeFRepository(string database)
        {
            _connectionString = $"Server=xxxx;Database={database};User Id=xxxx;Password=xxxx;Connection Timeout=5;TrustServerCertificate=True";
        }

        public AcceptationStatus GetAcceptationStatus(int ksefId)
        {
            const string SqlText = @"
            SELECT 
                CASE 
                    WHEN COUNT(*) = SUM(CASE WHEN AKC_Zaakceptowano = 1 THEN 1 ELSE 0 END) THEN 0
                    WHEN SUM(CASE WHEN AKC_Zaakceptowano = 1 THEN 1 ELSE 0 END) > 0 THEN 1
                    ELSE 2
                END AS AcceptationStatus
                FROM dbo.KSeFAkceptacje
                WHERE AKC_KSeFNumer = @KsefId AND AKC_WymagaAkceptacji = 1;";

            using (var connection = new SqlConnection(_connectionString))
            using (var command = new SqlCommand(SqlText, connection))
            {
                command.Parameters.AddWithValue("@KsefId", ksefId);

                connection.Open();
                var result = command.ExecuteScalar();

                return (AcceptationStatus)(result ?? AcceptationStatus.NotAccepted);
            }
        }

        public List<Acceptation> GetAcceptations(int ksefId)
        {
            const string SqlText = @"SELECT 
            AKC_Id,
            AKC_KSeFNumer,
            AKC_WymagaAkceptacji,
            AKC_Zaakceptowano,
            AKC_PrcNumer,
            AKC_Hierarchia,
            AKC_PrcAkceptujacy,
            AKC_DataAkceptacji,
            prc.Prc_Imie1 + ' ' + prc.Prc_Nazwisko as WorkerName,
            prcAkc.Prc_Imie1 + ' ' + prcAkc.Prc_Nazwisko as AcceptingWorkerName
            FROM dbo.KSeFAkceptacje
            join cdn.PrcKarty prc with(nolock) on prc.Prc_GIDNumer = AKC_PrcNumer
            left join cdn.PrcKarty prcAkc with(nolock) on prcAkc.Prc_GIDNumer = AKC_PrcAkceptujacy
            WHERE AKC_KSeFNumer = @KsefId;";

            var result = new List<Acceptation>();

            using (var connection = new SqlConnection(_connectionString))
            using (var command = new SqlCommand(SqlText, connection))
            {
                command.Parameters.AddWithValue("@KsefId", ksefId);

                connection.Open();

                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        result.Add(new Acceptation
                        {
                            Id = reader.GetInt32(reader.GetOrdinal("AKC_Id")),
                            KSeFId = reader.GetInt32(reader.GetOrdinal("AKC_KSeFNumer")),
                            AcceptationRequired = reader.GetBoolean(reader.GetOrdinal("AKC_WymagaAkceptacji")),
                            Hierarchy = reader.GetInt32(reader.GetOrdinal("AKC_Hierarchia")),
                            WorkerNumber = reader.GetInt32(reader.GetOrdinal("AKC_PrcNumer")),
                            Accepted = reader.GetBoolean(reader.GetOrdinal("AKC_Zaakceptowano")),
                            AcceptingWorker = reader.IsDBNull(reader.GetOrdinal("AKC_PrcAkceptujacy")) ? (int?)null : reader.GetInt32(reader.GetOrdinal("AKC_PrcAkceptujacy")),
                            AcceptationDate = reader.IsDBNull(reader.GetOrdinal("AKC_DataAkceptacji")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("AKC_DataAkceptacji")),

                            WorkerName = reader.IsDBNull(reader.GetOrdinal("WorkerName")) ? null : reader.GetString(reader.GetOrdinal("WorkerName")),
                            AcceptingWorkerName = reader.IsDBNull(reader.GetOrdinal("AcceptingWorkerName")) ? null : reader.GetString(reader.GetOrdinal("AcceptingWorkerName"))
                        });
                    }
                }
            }

            return result;
        }

        public void UpdateAcceptaions(List<AcceptationUpdate> updates)
        {
            const string SqlText = @"
            UPDATE dbo.KSeFAkceptacje
	            set AKC_Zaakceptowano = @IsAccepted,
	            AKC_PrcAkceptujacy = @AcceptionWorker,
                AKC_DataAkceptacji = GETDATE()
            WHERE AKC_Id = @Id";

            foreach (var update in updates)
            {
                using (var connection = new SqlConnection(_connectionString))
                using (var command = new SqlCommand(SqlText, connection))
                {
                    command.Parameters.AddWithValue("@IsAccepted", Convert.ToInt32(update.Accepted));
                    command.Parameters.AddWithValue("@AcceptionWorker", update.AcceptingWorker);
                    command.Parameters.AddWithValue("@Id", update.AcceptationId);

                    connection.Open();
                    var result = command.ExecuteNonQuery();

                }
            }
        }
    }
}
