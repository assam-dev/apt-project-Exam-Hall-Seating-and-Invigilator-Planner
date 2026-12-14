using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace ExamSeatPlanner.Data
{
    /// <summary>Central ADO.NET helper. Every query in the project goes through here
    /// and ALWAYS uses SqlParameter objects (SQL-injection safe).</summary>
    public static class Db
    {
        public static string ConnectionString
        {
            get { return ConfigurationManager.ConnectionStrings["ExamDb"].ConnectionString; }
        }

        public static SqlConnection CreateConnection()
        {
            return new SqlConnection(ConnectionString);
        }

        public static SqlParameter P(string name, object value)
        {
            return new SqlParameter(name, value ?? DBNull.Value);
        }

        /// <summary>SELECT -> DataTable using SqlDataAdapter.</summary>
        public static DataTable Query(string sql, params SqlParameter[] ps)
        {
            using (var con = CreateConnection())
            using (var da = new SqlDataAdapter(sql, con))
            {
                if (ps != null && ps.Length > 0) da.SelectCommand.Parameters.AddRange(ps);
                var dt = new DataTable();
                da.Fill(dt);
                return dt;
            }
        }

        /// <summary>INSERT / UPDATE / DELETE. Returns affected rows.</summary>
        public static int Execute(string sql, params SqlParameter[] ps)
        {
            using (var con = CreateConnection())
            using (var cmd = new SqlCommand(sql, con))
            {
                if (ps != null && ps.Length > 0) cmd.Parameters.AddRange(ps);
                con.Open();
                return cmd.ExecuteNonQuery();
            }
        }

        public static object Scalar(string sql, params SqlParameter[] ps)
        {
            using (var con = CreateConnection())
            using (var cmd = new SqlCommand(sql, con))
            {
                if (ps != null && ps.Length > 0) cmd.Parameters.AddRange(ps);
                con.Open();
                return cmd.ExecuteScalar();
            }
        }
    }
}
