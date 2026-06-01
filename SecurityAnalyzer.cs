using System;
using System.Collections.Generic;
using System.Linq;
using Npgsql;

namespace analyzer
{
    public class SecurityAnalyzer
    {
        private readonly string _connectionString;

        public SecurityAnalyzer(string connectionString)
        {
            _connectionString = connectionString;
        }

        public List<AnalysisResult> Analyze()
        {
            List<AnalysisResult> results = new List<AnalysisResult>();

            using var connection = new NpgsqlConnection(_connectionString);
            connection.Open();

            bool onlyPublicSchema = CheckSchemaCount(connection, results);

            if (!onlyPublicSchema)
            {
                CheckDuplicateFunctions(connection, results);
                CheckDuplicateTables(connection, results);
                CheckCreatePrivileges(connection, results);
            }

            CheckSuperuserSchemaOwner(connection, results);
            CheckSearchPath(connection, results);

            var secDefStats = CheckSecurityDefiner(connection, results);
            CheckSecurityDefinerSearchPath(
                connection,
                results,
                secDefStats.SecurityDefinerCount
            );

            CheckPublicExecute(connection, results);
            CheckPublicUsage(connection, results);

            return results;
        }

        private (int SecurityDefinerCount, int TotalFunctions) CheckSecurityDefiner(
            NpgsqlConnection connection,
            List<AnalysisResult> results)
        {
            const string totalQuery = @"
                SELECT COUNT(*)
                FROM pg_proc p
                JOIN pg_namespace n ON n.oid = p.pronamespace
                WHERE n.nspname NOT IN ('pg_catalog', 'information_schema')
                  AND n.nspname NOT LIKE 'pg_toast%'
                  AND n.nspname NOT LIKE 'pg_temp_%';
            ";

            const string secDefQuery = @"
                SELECT n.nspname, p.proname
                FROM pg_proc p
                JOIN pg_namespace n ON n.oid = p.pronamespace
                WHERE n.nspname NOT IN ('pg_catalog', 'information_schema')
                  AND n.nspname NOT LIKE 'pg_toast%'
                  AND n.nspname NOT LIKE 'pg_temp_%'
                  AND p.prosecdef = true
                ORDER BY n.nspname, p.proname;
            ";

            int totalFunctions = Convert.ToInt32(
                new NpgsqlCommand(totalQuery, connection).ExecuteScalar()
            );

            using var secDefCmd = new NpgsqlCommand(secDefQuery, connection);
            using var reader = secDefCmd.ExecuteReader();

            List<string> functionLines = new List<string>();

            while (reader.Read())
            {
                string schema = reader.GetString(0);
                string function = reader.GetString(1);
                functionLines.Add(
                    $"{functionLines.Count + 1}. Функция {function} в схеме {schema}"
                );
            }

            reader.Close();

            int secDefCount = functionLines.Count;

            if (totalFunctions == 0)
            {
                results.Add(new AnalysisResult(
                    "SECURITY DEFINER функции",
                    "Найдено 0 из 0 функций (0.0%).",
                    0,
                    0,
                    "Пользовательские функции отсутствуют."
                ));

                return (0, 0);
            }

            double percent = (double)secDefCount / totalFunctions * 100;
            int score = GetSecurityDefinerScore(percent);

            results.Add(new AnalysisResult(
                "SECURITY DEFINER функции",
                $"Найдено {secDefCount} из {totalFunctions} функций ({percent:F1}%).",
                score,
                secDefCount,
                secDefCount > 0
                    ? string.Join(Environment.NewLine, functionLines)
                    : "SECURITY DEFINER функции не обнаружены."
            ));

            return (secDefCount, totalFunctions);
        }

        private void CheckSecurityDefinerSearchPath(
            NpgsqlConnection connection,
            List<AnalysisResult> results,
            int securityDefinerCount)
        {
            const string query = @"
                SELECT n.nspname, p.proname
                FROM pg_proc p
                JOIN pg_namespace n ON n.oid = p.pronamespace
                WHERE n.nspname NOT IN ('pg_catalog', 'information_schema')
                  AND n.nspname NOT LIKE 'pg_toast%'
                  AND n.nspname NOT LIKE 'pg_temp_%'
                  AND p.prosecdef = true
                  AND (
                      p.proconfig IS NULL
                      OR NOT EXISTS (
                          SELECT 1
                          FROM unnest(p.proconfig) cfg
                          WHERE cfg LIKE 'search_path=%'
                      )
                  )
                ORDER BY n.nspname, p.proname;
            ";

            using var cmd = new NpgsqlCommand(query, connection);
            using var reader = cmd.ExecuteReader();

            List<string> functions = new List<string>();

            while (reader.Read())
            {
                string schema = reader.GetString(0);
                string function = reader.GetString(1);
                functions.Add(
                    $"{functions.Count + 1}. Функция {function} в схеме {schema}"
                );
            }

            reader.Close();

            if (securityDefinerCount == 0)
            {
                results.Add(new AnalysisResult(
                    "SECURITY DEFINER без фиксированного пути поиска",
                    "Найдено 0 из 0 SECURITY DEFINER функций без фиксированного search_path (0.0%).",
                    0,
                    0,
                    "SECURITY DEFINER функции отсутствуют."
                ));
                return;
            }

            int count = functions.Count;
            double percent = (double)count / securityDefinerCount * 100;
            int score = count > 0 ? 6 : 0;

            results.Add(new AnalysisResult(
                "SECURITY DEFINER без фиксированного пути поиска",
                $"Найдено {count} из {securityDefinerCount} SECURITY DEFINER функций без фиксированного search_path ({percent:F1}%).",
                score,
                count,
                count > 0
                    ? string.Join(Environment.NewLine, functions)
                    : "SECURITY DEFINER функции без фиксированного search_path не обнаружены."
            ));
        }

        private void CheckPublicExecute(
            NpgsqlConnection connection,
            List<AnalysisResult> results)
        {
            const string query = @"
                SELECT n.nspname, p.proname
                FROM pg_proc p
                JOIN pg_namespace n ON n.oid = p.pronamespace
                WHERE n.nspname NOT IN ('pg_catalog', 'information_schema')
                  AND n.nspname NOT LIKE 'pg_toast%'
                  AND n.nspname NOT LIKE 'pg_temp_%'
                  AND has_function_privilege('public', p.oid, 'EXECUTE')
                ORDER BY n.nspname, p.proname;
            ";

            using var cmd = new NpgsqlCommand(query, connection);
            using var reader = cmd.ExecuteReader();

            List<string> functions = new List<string>();

            while (reader.Read())
            {
                string schema = reader.GetString(0);
                string function = reader.GetString(1);
                functions.Add(
                    $"{functions.Count + 1}. Функция {function} в схеме {schema}"
                );
            }

            reader.Close();

            int count = functions.Count;

            results.Add(new AnalysisResult(
                "EXECUTE предоставлен PUBLIC",
                count > 0
                    ? $"EXECUTE предоставлен PUBLIC на {count} функций."
                    : "EXECUTE для PUBLIC не обнаружен.",
                count > 0 ? 3 : 0,
                count,
                count > 0
                    ? string.Join(Environment.NewLine, functions)
                    : "Функций с EXECUTE для PUBLIC не найдено."
            ));
        }

        private void CheckPublicUsage(
            NpgsqlConnection connection,
            List<AnalysisResult> results)
        {
            const string query = @"
                SELECT n.nspname
                FROM pg_namespace n
                WHERE n.nspname NOT IN ('pg_catalog', 'information_schema')
                  AND n.nspname NOT LIKE 'pg_toast%'
                  AND n.nspname NOT LIKE 'pg_temp_%'
                  AND has_schema_privilege('public', n.nspname, 'USAGE')
                ORDER BY n.nspname;
            ";

            using var cmd = new NpgsqlCommand(query, connection);
            using var reader = cmd.ExecuteReader();

            List<string> schemas = new List<string>();

            while (reader.Read())
            {
                schemas.Add(reader.GetString(0));
            }

            reader.Close();

            results.Add(new AnalysisResult(
                "USAGE предоставлен PUBLIC",
                schemas.Count > 0
                    ? $"USAGE предоставлен PUBLIC в {schemas.Count} схемах."
                    : "USAGE для PUBLIC не обнаружен.",
                schemas.Count > 0 ? 1 : 0,
                schemas.Count,
                schemas.Count > 0
                    ? string.Join(
                        Environment.NewLine,
                        schemas.Select((schema, index) =>
                            $"{index + 1}. Схема {schema} — общий доступ может расширять область видимости объектов")
                    )
                    : "Общий доступ USAGE для PUBLIC не найден."
            ));
        }

        private void CheckSearchPath(
            NpgsqlConnection connection,
            List<AnalysisResult> results)
        {
            string searchPath = new NpgsqlCommand(
                "SELECT current_setting('search_path');",
                connection
            ).ExecuteScalar()?.ToString() ?? "";

            bool hasPublic = searchPath
                .Split(',')
                .Select(x => x.Trim().Trim('"'))
                .Any(x => x == "public");

            bool publicFirst = searchPath
                .Split(',')
                .Select(x => x.Trim().Trim('"'))
                .FirstOrDefault() == "public";

            if (!hasPublic)
            {
                results.Add(new AnalysisResult(
                    "search_path",
                    "public не присутствует в search_path.",
                    0,
                    0,
                    "Фактор риска, связанный с public в search_path, не обнаружен."
                ));
                return;
            }

            results.Add(new AnalysisResult(
                "search_path",
                "public присутствует в search_path.",
                3,
                1,
                "Текущий search_path:" + Environment.NewLine +
                searchPath + Environment.NewLine + Environment.NewLine +
                "Наличие public может повлиять на безопасность поиска объектов."
            ));

            if (publicFirst)
            {
                results.Add(new AnalysisResult(
                    "search_path",
                    "public расположен первым в search_path.",
                    5,
                    1,
                    "Текущий search_path:" + Environment.NewLine +
                    searchPath + Environment.NewLine + Environment.NewLine +
                    "Положение public на первой позиции усиливает риск неявного разрешения объектов."
                ));
            }
        }

        private bool CheckSchemaCount(
            NpgsqlConnection connection,
            List<AnalysisResult> results)
        {
            const string query = @"
                SELECT schema_name
                FROM information_schema.schemata
                WHERE schema_name NOT IN ('pg_catalog', 'information_schema')
                  AND schema_name NOT LIKE 'pg_toast%'
                  AND schema_name NOT LIKE 'pg_temp_%'
                ORDER BY schema_name;
            ";

            List<string> schemas = new List<string>();

            using var cmd = new NpgsqlCommand(query, connection);
            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                schemas.Add(reader.GetString(0));
            }

            reader.Close();

            if (schemas.Count == 1 && schemas.Contains("public"))
            {
                bool publicCreate = HasPublicCreate(connection);

                results.Add(new AnalysisResult(
                    "Структура схем",
                    publicCreate
                        ? "Используется только схема public, PUBLIC имеет CREATE."
                        : "Используется только схема public, CREATE для PUBLIC запрещён.",
                    publicCreate ? 30 : 20,
                    1,
                    publicCreate
                        ? "Сценарий only-public: в базе используется только схема public, и роль PUBLIC имеет CREATE."
                        : "Сценарий only-public: используется только схема public, CREATE для PUBLIC запрещён."
                ));

                return true;
            }

            results.Add(new AnalysisResult(
                "Структура схем",
                $"Количество пользовательских схем: {schemas.Count}",
                0,
                schemas.Count,
                "Пользовательские схемы: " + string.Join(", ", schemas)
            ));

            return false;
        }

        private bool HasPublicCreate(NpgsqlConnection connection)
        {
            const string query =
                "SELECT has_schema_privilege('public', 'public', 'CREATE');";

            return Convert.ToBoolean(
                new NpgsqlCommand(query, connection).ExecuteScalar()
            );
        }

        private void CheckDuplicateFunctions(
            NpgsqlConnection connection,
            List<AnalysisResult> results)
        {
            const string totalQuery = @"
                SELECT COUNT(DISTINCT p.proname)
                FROM pg_proc p
                JOIN pg_namespace n ON n.oid = p.pronamespace
                WHERE n.nspname NOT IN ('pg_catalog', 'information_schema')
                  AND n.nspname NOT LIKE 'pg_toast%'
                  AND n.nspname NOT LIKE 'pg_temp_%';
            ";

            const string query = @"
                SELECT
                    p.proname AS function_name,
                    string_agg(n.nspname || '.' || p.proname || '()', ', ') AS locations
                FROM pg_proc p
                JOIN pg_namespace n ON n.oid = p.pronamespace
                WHERE n.nspname NOT IN ('pg_catalog', 'information_schema')
                  AND n.nspname NOT LIKE 'pg_toast%'
                  AND n.nspname NOT LIKE 'pg_temp_%'
                GROUP BY p.proname
                HAVING COUNT(DISTINCT n.nspname) > 1
                ORDER BY p.proname;
            ";

            int totalNames = Convert.ToInt32(
                new NpgsqlCommand(totalQuery, connection).ExecuteScalar()
            );

            using var cmd = new NpgsqlCommand(query, connection);
            using var reader = cmd.ExecuteReader();

            int duplicateCount = 0;
            List<string> details = new List<string>();

            while (reader.Read())
            {
                duplicateCount++;

                string functionName = reader.GetString(0);
                string locations = reader.GetString(1);

                string[] schemaList = locations.Split(", ")
                    .Select(ExtractSchemaName)
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToArray();

                details.Add(
                    $"Название функции: {functionName}()" + Environment.NewLine +
                    "Обнаружена в схемах:" + Environment.NewLine +
                    string.Join(
                        Environment.NewLine,
                        schemaList.Select(x => $"   • {x}")
                    )
                );
            }

            reader.Close();

            double percent = totalNames == 0
                ? 0
                : (double)duplicateCount / totalNames * 100;

            int score = GetDuplicateFunctionsScore(percent);

            results.Add(new AnalysisResult(
                "Дубликаты функций",
                $"Найдено {duplicateCount} из {totalNames} дублирующихся имён функций ({percent:F1}%).",
                score,
                duplicateCount,
                duplicateCount > 0
                    ? string.Join(Environment.NewLine + Environment.NewLine, details)
                    : "Дубликаты функций между схемами не обнаружены."
            ));
        }

        private void CheckDuplicateTables(
            NpgsqlConnection connection,
            List<AnalysisResult> results)
        {
            const string totalQuery = @"
                SELECT COUNT(DISTINCT c.relname)
                FROM pg_class c
                JOIN pg_namespace n ON n.oid = c.relnamespace
                WHERE n.nspname NOT IN ('pg_catalog', 'information_schema')
                  AND n.nspname NOT LIKE 'pg_toast%'
                  AND n.nspname NOT LIKE 'pg_temp_%'
                  AND c.relkind = 'r';
            ";

            const string query = @"
                SELECT
                    c.relname AS table_name,
                    string_agg(n.nspname || '.' || c.relname, ', ') AS locations
                FROM pg_class c
                JOIN pg_namespace n ON n.oid = c.relnamespace
                WHERE n.nspname NOT IN ('pg_catalog', 'information_schema')
                  AND n.nspname NOT LIKE 'pg_toast%'
                  AND n.nspname NOT LIKE 'pg_temp_%'
                  AND c.relkind = 'r'
                GROUP BY c.relname
                HAVING COUNT(DISTINCT n.nspname) > 1
                ORDER BY c.relname;
            ";

            int totalNames = Convert.ToInt32(
                new NpgsqlCommand(totalQuery, connection).ExecuteScalar()
            );

            using var cmd = new NpgsqlCommand(query, connection);
            using var reader = cmd.ExecuteReader();

            int duplicateCount = 0;
            List<string> details = new List<string>();

            while (reader.Read())
            {
                duplicateCount++;

                string tableName = reader.GetString(0);
                string locations = reader.GetString(1);

                string[] schemaList = locations.Split(", ")
                    .Select(ExtractSchemaName)
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToArray();

                details.Add(
                    $"Название таблицы: {tableName}" + Environment.NewLine +
                    "Обнаружена в схемах:" + Environment.NewLine +
                    string.Join(
                        Environment.NewLine,
                        schemaList.Select(x => $"   • {x}")
                    )
                );
            }

            reader.Close();

            double percent = totalNames == 0
                ? 0
                : (double)duplicateCount / totalNames * 100;

            int score = GetDuplicateTablesScore(percent);

            results.Add(new AnalysisResult(
                "Дубликаты таблиц",
                $"Найдено {duplicateCount} из {totalNames} дублирующихся имён таблиц ({percent:F1}%).",
                score,
                duplicateCount,
                duplicateCount > 0
                    ? string.Join(Environment.NewLine + Environment.NewLine, details)
                    : "Дубликаты таблиц между схемами не обнаружены."
            ));
        }

        private void CheckCreatePrivileges(
            NpgsqlConnection connection,
            List<AnalysisResult> results)
        {
            int totalRoles = GetTotalRolesCount(connection);
            HashSet<string> rolesWithCreate = GetRolesWithCreate(connection);
            bool publicHasCreate = rolesWithCreate.Contains("public");

            double percent = totalRoles == 0
                ? 0
                : (double)rolesWithCreate.Count / totalRoles * 100;

            string ownerScopeDetails = BuildCreateOwnerScopeDetails(connection);

            int score;
            if (publicHasCreate)
                score = 7;
            else if (percent <= 0)
                score = 0;
            else if (percent < 10)
                score = 2;
            else if (percent <= 30)
                score = 4;
            else
                score = 5;

            bool multipleRoles = rolesWithCreate.Count > 1;
            string resultText = $"CREATE предоставлен {rolesWithCreate.Count} из {totalRoles} ролей ({percent:F1}%).";
            if (multipleRoles)
                resultText += " CREATE предоставлен нескольким ролям.";
            if (publicHasCreate)
                resultText += " CREATE предоставлен PUBLIC.";

            string details = ownerScopeDetails + Environment.NewLine + Environment.NewLine +
                (rolesWithCreate.Count > 0
                    ? "Роли, которые фактически имеют право CREATE: " + string.Join(", ", rolesWithCreate.OrderBy(x => x))
                    : "Роли с фактическим CREATE в пользовательских схемах не обнаружены.");

            results.Add(new AnalysisResult(
                "CREATE в схемах",
                resultText,
                score,
                rolesWithCreate.Count,
                details
            ));
        }

        private int GetTotalRolesCount(NpgsqlConnection connection)
        {
            const string query = @"
                SELECT COUNT(*)
                FROM pg_roles
                WHERE rolname !~ '^pg_';
            ";

            return Convert.ToInt32(new NpgsqlCommand(query, connection).ExecuteScalar());
        }

        private HashSet<string> GetRolesWithCreate(NpgsqlConnection connection)
        {
            const string query = @"
                SELECT DISTINCT r.rolname
                FROM pg_roles r
                WHERE r.rolname !~ '^pg_'
                  AND EXISTS (
                      SELECT 1
                      FROM pg_namespace n
                      WHERE n.nspname NOT IN ('pg_catalog', 'information_schema')
                        AND n.nspname NOT LIKE 'pg_toast%'
                        AND n.nspname NOT LIKE 'pg_temp_%'
                        AND has_schema_privilege(r.rolname, n.nspname, 'CREATE')
                  );
            ";

            using var cmd = new NpgsqlCommand(query, connection);
            using var reader = cmd.ExecuteReader();

            HashSet<string> roles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            while (reader.Read())
            {
                roles.Add(reader.GetString(0));
            }

            reader.Close();
            return roles;
        }

        private string BuildCreateOwnerScopeDetails(NpgsqlConnection connection)
        {
            const string query = @"
                SELECT
                    n.nspname AS schema_name,
                    pg_get_userbyid(n.nspowner) AS owner_name,
                    array_remove(
                        array_agg(
                            DISTINCT CASE
                                WHEN has_schema_privilege(r.rolname, n.nspname, 'CREATE')
                                THEN r.rolname
                                ELSE NULL
                            END
                        ),
                        NULL
                    ) AS create_roles
                FROM pg_namespace n
                CROSS JOIN pg_roles r
                WHERE n.nspname NOT IN ('pg_catalog', 'information_schema')
                  AND n.nspname NOT LIKE 'pg_toast%'
                  AND n.nspname NOT LIKE 'pg_temp_%'
                  AND r.rolname !~ '^pg_'
                GROUP BY n.nspname, n.nspowner
                ORDER BY n.nspname;
            ";

            using var cmd = new NpgsqlCommand(query, connection);
            using var reader = cmd.ExecuteReader();

            List<string> lines = new List<string>();

            while (reader.Read())
            {
                string schema = reader.GetString(0);
                string owner = reader.GetString(1);
                string[] roles = ReadTextArray(reader.GetValue(2));

                if (roles.Length == 0)
                    continue;

                string[] nonOwnerRoles = roles
                    .Where(x => !string.Equals(x, owner, StringComparison.OrdinalIgnoreCase))
                    .ToArray();

                lines.Add(
                    $"Схема: {schema}" + Environment.NewLine +
                    $"Владелец: {owner}" + Environment.NewLine +
                    (nonOwnerRoles.Length == 0
                        ? "CREATE принадлежит только владельцу схемы."
                        : "CREATE имеют роли, отличные от владельца: " + string.Join(", ", nonOwnerRoles))
                );
            }

            reader.Close();

            if (lines.Count == 0)
                return "Проверка распределения CREATE по владельцам схем не выявила назначений.";

            return string.Join(Environment.NewLine + Environment.NewLine, lines);
        }

        private void CheckSuperuserSchemaOwner(
            NpgsqlConnection connection,
            List<AnalysisResult> results)
        {
            const string query = @"
                SELECT n.nspname, r.rolname
                FROM pg_namespace n
                JOIN pg_roles r ON r.oid = n.nspowner
                WHERE n.nspname NOT IN ('pg_catalog', 'information_schema')
                  AND n.nspname NOT LIKE 'pg_toast%'
                  AND n.nspname NOT LIKE 'pg_temp_%'
                  AND r.rolsuper = true
                ORDER BY n.nspname;
            ";

            using var cmd = new NpgsqlCommand(query, connection);
            using var reader = cmd.ExecuteReader();

            List<string> schemas = new List<string>();

            while (reader.Read())
            {
                string schema = reader.GetString(0);
                string owner = reader.GetString(1);
                schemas.Add(
                    $"{schemas.Count + 1}. Схема {schema} принадлежит суперпользователю {owner}"
                );
            }

            reader.Close();

            results.Add(new AnalysisResult(
                "Схема принадлежит суперпользователю",
                schemas.Count > 0
                    ? $"Схема принадлежит суперпользователю: {schemas.Count}"
                    : "Схема суперпользователю не принадлежит.",
                schemas.Count > 0 ? 5 : 0,
                schemas.Count,
                schemas.Count > 0
                    ? string.Join(Environment.NewLine, schemas)
                    : "Схемы с владельцем-суперпользователем не обнаружены."
            ));
        }

        private int GetSecurityDefinerScore(double percent)
        {
            if (percent <= 0)
                return 0;

            if (percent < 10)
                return 2;

            if (percent <= 25)
                return 4;

            return 6;
        }

        private int GetDuplicateFunctionsScore(double percent)
        {
            if (percent <= 0)
                return 0;

            if (percent < 10)
                return 2;

            if (percent <= 25)
                return 4;

            return 6;
        }

        private int GetDuplicateTablesScore(double percent)
        {
            if (percent <= 0)
                return 0;

            if (percent < 15)
                return 1;

            if (percent <= 35)
                return 2;

            return 3;
        }

        private string[] ReadTextArray(object value)
        {
            if (value == DBNull.Value)
                return Array.Empty<string>();

            if (value is string[] direct)
                return direct.Where(x => !string.IsNullOrWhiteSpace(x)).ToArray();

            if (value is Array array)
            {
                return array
                    .Cast<object?>()
                    .Select(x => x?.ToString() ?? "")
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .ToArray();
            }

            return Array.Empty<string>();
        }

        private string ExtractSchemaName(string location)
        {
            if (string.IsNullOrWhiteSpace(location))
                return "";

            string value = location.Trim();
            int dotIndex = value.IndexOf('.');

            if (dotIndex <= 0)
                return value;

            return value.Substring(0, dotIndex);
        }
    }
}
