using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Data.SqlClient;

namespace HospitalManagementSystem.Models
{
    internal static class AccountIdentity
    {
        private const int MaxUsernameLength = 100;
        private const int MaxEmailLength = 254;

        public static Dictionary<string, string> Validate(Users user)
        {
            var errors = new Dictionary<string, string>();
            user.Username = (user.Username ?? string.Empty).Trim();
            user.Email = (user.Email ?? string.Empty).Trim();

            if (user.Username.Length == 0)
                errors.Add(nameof(user.Username), "Enter a username.");
            else if (user.Username.Length > MaxUsernameLength)
                errors.Add(nameof(user.Username), "Enter a username with 100 characters or fewer.");

            if (user.Email.Length == 0)
                errors.Add(nameof(user.Email), "Enter an email address.");
            else if (user.Email.Length > MaxEmailLength || !new EmailAddressAttribute().IsValid(user.Email))
                errors.Add(nameof(user.Email), "Enter a valid email address with 254 characters or fewer.");

            return errors;
        }

        public static Dictionary<string, string> FindConflicts(SqlConnection connection, SqlTransaction transaction, Users user, int? excludedUserId = null)
        {
            // Hold the locks through the account write so simultaneous saves cannot claim the same identity.
            const string query = @"
                SELECT
                    COALESCE(MAX(CASE WHEN LTRIM(RTRIM(Username)) COLLATE Latin1_General_100_CI_AS = @Username THEN 1 ELSE 0 END), 0),
                    COALESCE(MAX(CASE WHEN LTRIM(RTRIM(Email)) COLLATE Latin1_General_100_CI_AS = @Email THEN 1 ELSE 0 END), 0)
                FROM dbo.Users WITH (UPDLOCK, HOLDLOCK)
                WHERE @ExcludedUserID IS NULL OR UserID <> @ExcludedUserID;";

            var errors = new Dictionary<string, string>();
            using (var command = new SqlCommand(query, connection, transaction))
            {
                AddParameters(command, user);
                command.Parameters.Add("@ExcludedUserID", SqlDbType.Int).Value = (object)excludedUserId ?? DBNull.Value;
                using (var reader = command.ExecuteReader())
                {
                    reader.Read();
                    if (reader.GetInt32(0) == 1)
                        errors.Add(nameof(user.Username), "This username is already in use. Choose another.");
                    if (reader.GetInt32(1) == 1)
                        errors.Add(nameof(user.Email), "This email address is already in use. Use a different email address.");
                }
            }

            return errors;
        }

        public static void AddParameters(SqlCommand command, Users user)
        {
            command.Parameters.Add("@Username", SqlDbType.NVarChar, MaxUsernameLength).Value = user.Username;
            command.Parameters.Add("@Email", SqlDbType.NVarChar, MaxEmailLength).Value = user.Email;
        }
    }
}
