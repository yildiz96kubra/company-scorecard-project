namespace ScoreCard.Organizations.Persistence;

/// <summary>
/// İlk migration'ın RLS bölümü (H1 katman 2). Uygulama rolü <c>scorecard_app</c> giriş yapamayan bir
/// gruptur; uygulamanın giriş kullanıcısı bu gruba üye olur (README). Rol tablo sahibi değildir ve
/// <c>BYPASSRLS</c> taşımaz; RLS'yi kapatamaz. Politika <c>app.current_org</c> ayarını okur; ayar
/// boşsa hiçbir satır görünmez. FORCE: tablo sahibi de politikaya tabidir.
/// </summary>
internal static class RowLevelSecurity
{
    private const string CurrentOrg = "NULLIF(current_setting('app.current_org', true), '')::uuid";

    private const string UserVisible = "EXISTS (SELECT 1 FROM organizations.users u WHERE u.id = user_id)";

    public const string Up = $"""
        DO $$
        BEGIN
            IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = '{OrganizationsDatabase.AppRole}') THEN
                CREATE ROLE {OrganizationsDatabase.AppRole} NOLOGIN NOBYPASSRLS;
            END IF;
        END
        $$;

        GRANT USAGE ON SCHEMA organizations TO {OrganizationsDatabase.AppRole};
        GRANT SELECT, INSERT, UPDATE, DELETE ON organizations.organizations, organizations.users,
            organizations.user_claims, organizations.user_logins, organizations.user_tokens
            TO {OrganizationsDatabase.AppRole};
        GRANT USAGE ON ALL SEQUENCES IN SCHEMA organizations TO {OrganizationsDatabase.AppRole};
        GRANT SELECT, INSERT ON organizations.account_directory TO {OrganizationsDatabase.AppRole};

        ALTER TABLE organizations.organizations ENABLE ROW LEVEL SECURITY;
        ALTER TABLE organizations.organizations FORCE ROW LEVEL SECURITY;
        CREATE POLICY tenant_isolation ON organizations.organizations
            USING (id = {CurrentOrg}) WITH CHECK (id = {CurrentOrg});

        ALTER TABLE organizations.users ENABLE ROW LEVEL SECURITY;
        ALTER TABLE organizations.users FORCE ROW LEVEL SECURITY;
        CREATE POLICY tenant_isolation ON organizations.users
            USING (org_id = {CurrentOrg}) WITH CHECK (org_id = {CurrentOrg});

        ALTER TABLE organizations.user_claims ENABLE ROW LEVEL SECURITY;
        ALTER TABLE organizations.user_claims FORCE ROW LEVEL SECURITY;
        CREATE POLICY tenant_isolation ON organizations.user_claims USING ({UserVisible}) WITH CHECK ({UserVisible});

        ALTER TABLE organizations.user_logins ENABLE ROW LEVEL SECURITY;
        ALTER TABLE organizations.user_logins FORCE ROW LEVEL SECURITY;
        CREATE POLICY tenant_isolation ON organizations.user_logins USING ({UserVisible}) WITH CHECK ({UserVisible});

        ALTER TABLE organizations.user_tokens ENABLE ROW LEVEL SECURITY;
        ALTER TABLE organizations.user_tokens FORCE ROW LEVEL SECURITY;
        CREATE POLICY tenant_isolation ON organizations.user_tokens USING ({UserVisible}) WITH CHECK ({UserVisible});
        """;

    /// <summary>
    /// Kiracısız e-posta dizini (Y5) veritabanında da kapalı: uygulama rolü tabloyu okuyamaz, yalnız
    /// verilen TEK e-postanın kaydını döndüren fonksiyonu çağırabilir. Uygulama katmanı aşılsa bile
    /// bütün kurumların e-posta listesi dökülemez (AC-13, R12). Fonksiyon sahibin yetkisiyle çalışır
    /// (SECURITY DEFINER); arama yolu sabit. Kayıt için INSERT kalır: tekillik ihlali SELECT
    /// olmadan da yükselir (409 akışı).
    /// </summary>
    public const string DirectoryLookupUp = $"""
        REVOKE SELECT ON organizations.account_directory FROM {OrganizationsDatabase.AppRole};

        CREATE FUNCTION organizations.find_account(p_normalized_email text)
            RETURNS TABLE (normalized_email varchar(256), user_id uuid, org_id uuid)
            LANGUAGE sql STABLE SECURITY DEFINER
            SET search_path = pg_catalog, pg_temp
        AS $$
            SELECT d.normalized_email, d.user_id, d.org_id
            FROM organizations.account_directory d
            WHERE d.normalized_email = p_normalized_email
        $$;

        REVOKE ALL ON FUNCTION organizations.find_account(text) FROM PUBLIC;
        GRANT EXECUTE ON FUNCTION organizations.find_account(text) TO {OrganizationsDatabase.AppRole};
        """;

    public const string DirectoryLookupDown = $"""
        DROP FUNCTION organizations.find_account(text);
        GRANT SELECT ON organizations.account_directory TO {OrganizationsDatabase.AppRole};
        """;
}
