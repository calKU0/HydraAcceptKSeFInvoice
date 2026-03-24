using System;

namespace HydraAcceptKSeFInvoice.Repositories
{
    public class OperatorRepository
    {
        private readonly string _connectionString;

        public OperatorRepository(string database)
        {
            _connectionString = $"Server=xxxx;Database={database};User Id=xxxx;Password=xxxx;Connection Timeout=5;TrustServerCertificate=True";
        }

        public int GetWorkerId(int operatorId)
        {
            const string SqlText = @"SELECT TOP 1 Ope_PrcNumer FROM cdn.OpeKarty WHERE Ope_GIDNumer = @OperatorId;";
            using (var connection = new System.Data.SqlClient.SqlConnection(_connectionString))
            using (var command = new System.Data.SqlClient.SqlCommand(SqlText, connection))
            {
                command.Parameters.AddWithValue("@OperatorId", operatorId);
                connection.Open();
                var result = command.ExecuteScalar();
                return result != null ? Convert.ToInt32(result) : -1;
            }
        }
    }
}
