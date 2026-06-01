using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Npgsql;
using System.Data;

namespace analyzer
{
    public class DatabaseService
    {
        private readonly string _connectionString;

        public class SchemaInfo
        {
            public string Owner { get; set; } = "";
            public bool PublicUsage { get; set; }
            public bool PublicCreate { get; set; }
            public bool OwnerIsSuperuser { get; set; }
        }

        public class TableInfo
        {
            public string Owner { get; set; } = "";
            public int ColumnCount { get; set; }
        }

        public class FunctionInfo
        {
            public string Owner { get; set; } = "";
            public bool SecurityDefiner { get; set; }
            public bool PublicExecute { get; set; }
            public bool FixedSearchPath { get; set; }
        }

        public DatabaseService(string connectionString)
        {
            _connectionString = connectionString;
        }

        public List<string> GetSchemaNames()
        {
            string query = @"
                SELECT schema_name
                FROM information_schema.schemata
                WHERE schema_name NOT IN ('pg_catalog', 'information_schema')
                ORDER BY schema_name;
            ";

            return ExecuteStringList(query);
        }

        public List<string> GetTableNames(string schema)
        {
            string query = @"
                SELECT table_name
                FROM information_schema.tables
                WHERE table_schema = @schema
                  AND table_type = 'BASE TABLE'
                ORDER BY table_name;
            ";

            return ExecuteStringList(query, schema);
        }

        public List<string> GetViewNames(string schema)
        {
            string query = @"
                SELECT table_name
                FROM information_schema.views
                WHERE table_schema = @schema
                ORDER BY table_name;
            ";

            return ExecuteStringList(query, schema);
        }

        public List<string> GetSequenceNames(string schema)
        {
            string query = @"
                SELECT sequence_name
                FROM information_schema.sequences
                WHERE sequence_schema = @schema
                ORDER BY sequence_name;
            ";

            return ExecuteStringList(query, schema);
        }

        public List<string> GetFunctionNames(string schema)
        {
            string query = @"
                SELECT p.proname
                FROM pg_proc p
                JOIN pg_namespace n ON n.oid = p.pronamespace
                WHERE n.nspname = @schema
                ORDER BY p.proname;
            ";

            return ExecuteStringList(query, schema);
        }

        public SchemaInfo? GetSchemaInfo(string schema)
        {
            string query = @"
                SELECT
                    pg_get_userbyid(n.nspowner) AS owner_name,
                    has_schema_privilege('public', n.nspname, 'USAGE') AS public_usage,
                    has_schema_privilege('public', n.nspname, 'CREATE') AS public_create,
                    r.rolsuper AS owner_is_superuser
                FROM pg_namespace n
                JOIN pg_roles r ON r.oid = n.nspowner
                WHERE n.nspname = @schema;
            ";

            using var connection = new NpgsqlConnection(_connectionString);
            connection.Open();

            using var cmd = new NpgsqlCommand(query, connection);
            cmd.Parameters.AddWithValue("schema", schema);

            using var reader = cmd.ExecuteReader();

            if (!reader.Read())
                return null;

            return new SchemaInfo
            {
                Owner = reader.GetString(0),
                PublicUsage = reader.GetBoolean(1),
                PublicCreate = reader.GetBoolean(2),
                OwnerIsSuperuser = reader.GetBoolean(3)
            };
        }

        public TableInfo? GetTableInfo(string schema, string table)
        {
            string query = @"
                SELECT
                    pg_get_userbyid(c.relowner) AS owner_name,
                    COUNT(a.attname) AS column_count
                FROM pg_class c
                JOIN pg_namespace n ON n.oid = c.relnamespace
                LEFT JOIN pg_attribute a
                    ON a.attrelid = c.oid
                   AND a.attnum > 0
                   AND NOT a.attisdropped
                WHERE n.nspname = @schema
                  AND c.relname = @table
                  AND c.relkind = 'r'
                GROUP BY c.relowner;
            ";

            using var connection = new NpgsqlConnection(_connectionString);
            connection.Open();

            using var cmd = new NpgsqlCommand(query, connection);
            cmd.Parameters.AddWithValue("schema", schema);
            cmd.Parameters.AddWithValue("table", table);

            using var reader = cmd.ExecuteReader();

            if (!reader.Read())
                return null;

            return new TableInfo
            {
                Owner = reader.GetString(0),
                ColumnCount = Convert.ToInt32(reader.GetValue(1))
            };
        }

        public string? GetViewInfo(string schema, string view)
        {
            return ObjectExists(schema, view, "v") ? schema : null;
        }

        public string? GetSequenceInfo(string schema, string sequence)
        {
            return ObjectExists(schema, sequence, "S") ? schema : null;
        }

        public FunctionInfo? GetFunctionInfo(string schema, string function)
        {
            string query = @"
                SELECT
                    pg_get_userbyid(p.proowner) AS owner_name,
                    p.prosecdef,
                    has_function_privilege('public', p.oid, 'EXECUTE') AS public_execute,
                    CASE
                        WHEN p.proconfig IS NULL THEN false
                        ELSE EXISTS (
                            SELECT 1
                            FROM unnest(p.proconfig) cfg
                            WHERE cfg LIKE 'search_path=%'
                        )
                    END AS fixed_search_path
                FROM pg_proc p
                JOIN pg_namespace n ON n.oid = p.pronamespace
                WHERE n.nspname = @schema
                  AND p.proname = @function
                LIMIT 1;
            ";

            using var connection = new NpgsqlConnection(_connectionString);
            connection.Open();

            using var cmd = new NpgsqlCommand(query, connection);
            cmd.Parameters.AddWithValue("schema", schema);
            cmd.Parameters.AddWithValue("function", function);

            using var reader = cmd.ExecuteReader();

            if (!reader.Read())
                return null;

            return new FunctionInfo
            {
                Owner = reader.GetString(0),
                SecurityDefiner = reader.GetBoolean(1),
                PublicExecute = reader.GetBoolean(2),
                FixedSearchPath = reader.GetBoolean(3)
            };
        }

        private List<string> ExecuteStringList(string query, string? schema = null)
        {
            using var connection = new NpgsqlConnection(_connectionString);
            connection.Open();

            using var cmd = new NpgsqlCommand(query, connection);

            if (schema != null)
                cmd.Parameters.AddWithValue("schema", schema);

            using var reader = cmd.ExecuteReader();
            List<string> values = new List<string>();

            while (reader.Read())
            {
                values.Add(reader.GetString(0));
            }

            return values;
        }

        private bool ObjectExists(string schema, string name, string relKind)
        {
            string query = @"
                SELECT EXISTS (
                    SELECT 1
                    FROM pg_class c
                    JOIN pg_namespace n ON n.oid = c.relnamespace
                    WHERE n.nspname = @schema
                      AND c.relname = @name
                      AND c.relkind = CAST(@relkind AS ""char"")
                );
            ";

            using var connection = new NpgsqlConnection(_connectionString);
            connection.Open();

            using var cmd = new NpgsqlCommand(query, connection);
            cmd.Parameters.AddWithValue("schema", schema);
            cmd.Parameters.AddWithValue("name", name);
            cmd.Parameters.AddWithValue("relkind", relKind);

            return Convert.ToBoolean(cmd.ExecuteScalar());
        }

        public DataTable GetSchemas()
        {
            using var connection = new NpgsqlConnection(_connectionString);
            connection.Open();

            string query = @"
                SELECT
                    n.nspname AS schema_name,
                    pg_get_userbyid(n.nspowner) AS owner_name,
                    r.rolsuper AS owner_is_superuser,
                    has_schema_privilege('public', n.nspname, 'USAGE') AS public_usage,
                    has_schema_privilege('public', n.nspname, 'CREATE') AS public_create
                FROM pg_namespace n
                JOIN pg_roles r ON r.oid = n.nspowner
                WHERE n.nspname NOT IN ('pg_catalog', 'information_schema')
                  AND n.nspname NOT LIKE 'pg_toast%'
                  AND n.nspname NOT LIKE 'pg_temp_%'
                ORDER BY n.nspname;
            ";

            using var adapter = new NpgsqlDataAdapter(query, connection);

            DataTable table = new DataTable();
            adapter.Fill(table);

            return table;
        }

        public DataTable GetPrivileges()
        {
            using var connection =
                new NpgsqlConnection(_connectionString);

            connection.Open();

            string query = @"
                SELECT
                    grantee,
                    table_schema,
                    table_name,
                    privilege_type

                FROM information_schema.table_privileges

                WHERE table_schema NOT IN
                    ('pg_catalog', 'information_schema')

                ORDER BY
                    table_schema,
                    table_name,
                    grantee;
            ";

            using var adapter =
                new NpgsqlDataAdapter(query, connection);

            DataTable table = new DataTable();

            adapter.Fill(table);

            return table;
        }
    }
}
