namespace RestaurantPOS;

public static class AuditService
{
    public static void Log(string entity, string entityId, string action, string actor, string beforeJson = "", string afterJson = "", string reason = "")
    {
        try
        {
            Database.Execute(@"INSERT INTO AuditLog(Entity, EntityId, Action, Actor, BeforeJson, AfterJson, Reason, CreatedAt)
                               VALUES(@e, @eid, @a, @actor, @before, @after, @reason, @now)", c =>
            {
                c.Parameters.AddWithValue("@e", entity ?? string.Empty);
                c.Parameters.AddWithValue("@eid", entityId ?? string.Empty);
                c.Parameters.AddWithValue("@a", action ?? string.Empty);
                c.Parameters.AddWithValue("@actor", string.IsNullOrWhiteSpace(actor) ? AppSession.DisplayName : actor);
                c.Parameters.AddWithValue("@before", beforeJson ?? string.Empty);
                c.Parameters.AddWithValue("@after", afterJson ?? string.Empty);
                c.Parameters.AddWithValue("@reason", reason ?? string.Empty);
                c.Parameters.AddWithValue("@now", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            });
        }
        catch
        {
            // Audit logging must never break the POS flow.
        }
    }
}
