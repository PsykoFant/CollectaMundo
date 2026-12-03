using CollectaMundo.Infrastructure.CardImages.Models;
using System.Data.SQLite;

namespace CollectaMundo.Infrastructure.CardImages
{
    public class CardImageRepo : ICardImageRepo
    {
        public async Task<string?> GetScryfallIdByUuidAsync(string uuid, SQLiteConnection conn)
        {
            string query = "SELECT scryfallId FROM cardIdentifiers WHERE uuid = @uuid UNION ALL SELECT scryfallId FROM tokenIdentifiers WHERE uuid = @uuid";

            using var selectCommand = new SQLiteCommand(query, conn);
            selectCommand.Parameters.AddWithValue("@uuid", uuid);
            using var reader = await selectCommand.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return reader["scryfallId"].ToString();
            }
            return null;
        }
        public async Task<string?> GetImagePromoTypeByUuidAsync(string uuid, SQLiteConnection conn)
        {
            string query = "SELECT promoTypes FROM cards WHERE uuid = @uuid UNION ALL SELECT promoTypes FROM tokens WHERE uuid = @uuid";
            using var selectCommand = new SQLiteCommand(query, conn);
            selectCommand.Parameters.AddWithValue("@uuid", uuid);
            using var reader = await selectCommand.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return reader["promoTypes"].ToString();
            }
            return null;
        }
        public async Task<CardImageMetadata?> GetImageMetadataByUuidAsync(string uuid, SQLiteConnection conn)
        {
            const string sql = @"
                SELECT
                    c.promoTypes AS PromoType,
                    s.name       AS SetName
                FROM cards c
                JOIN sets s ON s.code = c.setCode
                WHERE c.uuid = @uuid

                UNION ALL

                SELECT
                    t.promoTypes AS PromoType,
                    s.name       AS SetName
                FROM tokens t
                JOIN sets s ON s.tokenSetCode = t.setCode
                WHERE t.uuid = @uuid
                LIMIT 1;
            ";

            using var cmd = new SQLiteCommand(sql, conn);
            cmd.Parameters.AddWithValue("@uuid", uuid);

            using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return new CardImageMetadata(
                    reader["PromoType"]?.ToString(),
                    reader["SetName"]?.ToString());
            }

            return null;
        }
        public async Task<(string ScryfallId, string Uuid)?> GetScryfallIdByNameAsync(string name, SQLiteConnection conn)
        {
            string query = @"
                WITH cardName(name) AS (
                    SELECT @name
                )
                SELECT scryfallId, uuid FROM cardIdentifiers
                WHERE uuid = (
                    SELECT uuid
                    FROM cards
                    WHERE name = (SELECT name FROM cardName)
                      AND setCode = (
                          SELECT code
                          FROM sets
                          WHERE code IN (
                              SELECT DISTINCT setCode
                              FROM cards
                              WHERE name = (SELECT name FROM cardName)
                          )
                          ORDER BY releaseDate ASC
                          LIMIT 1
                      )
                )
                UNION ALL
                SELECT scryfallId, uuid FROM tokenIdentifiers
                WHERE uuid = (
                    SELECT uuid
                    FROM tokens
                    WHERE name = (SELECT name FROM cardName)
                      AND setCode = (
                          SELECT tokenSetCode
                          FROM sets
                          WHERE code IN (
                              SELECT DISTINCT setCode
                              FROM tokens
                              WHERE name = (SELECT name FROM cardName)
                          )
                          ORDER BY releaseDate ASC
                          LIMIT 1
                      )
                );";

            using var selectCommand = new SQLiteCommand(query, conn);
            selectCommand.Parameters.AddWithValue("@name", name);

            using var reader = await selectCommand.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                string scryfallId = reader["scryfallId"]?.ToString() ?? "";
                string uuid = reader["uuid"]?.ToString() ?? "";
                return (scryfallId, uuid);
            }

            return null;
        }
        public async Task<string?> GetOtherFaceScryfallIdByUuidAsync(string uuid, SQLiteConnection conn)
        {
            string query = @"
                WITH input(uuid) AS (
                  SELECT @uuid
                ),
                face_ids(str, rest) AS (
                  SELECT
                    '', (SELECT otherFaceIds FROM cards WHERE uuid = (SELECT uuid FROM input))
                  UNION ALL
                  SELECT
                    TRIM(SUBSTR(rest, 0, INSTR(rest || ',', ','))),
                    LTRIM(SUBSTR(rest, INSTR(rest || ',', ',') + 1))
                  FROM face_ids
                  WHERE rest <> ''
                )
                SELECT ci.scryfallId
                FROM face_ids
                JOIN cards c ON c.uuid = face_ids.str
                JOIN cardIdentifiers ci ON ci.uuid = c.uuid
                WHERE c.side = 'b';";


            using var selectCommand = new SQLiteCommand(query, conn);
            selectCommand.Parameters.AddWithValue("@uuid", uuid);

            using var reader = await selectCommand.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return reader["scryfallId"].ToString();
            }

            return null;
        }
    }
}
