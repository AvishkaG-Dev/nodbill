-- Second line of defence. The API checks access too, but if it ever forgets, these rules still hold.
CREATE FUNCTION app_user() RETURNS uuid LANGUAGE sql STABLE AS
$$ SELECT nullif(current_setting('app.user_id', true), '')::uuid $$;
CREATE FUNCTION app_org() RETURNS uuid LANGUAGE sql STABLE AS
$$ SELECT nullif(current_setting('app.org_id', true), '')::uuid $$;

GRANT USAGE ON SCHEMA public TO nodbill_app;
GRANT SELECT, INSERT, UPDATE ON users, external_identities, memberships, customers, projects, invitations TO nodbill_app;
GRANT SELECT, UPDATE ON organizations TO nodbill_app;
GRANT SELECT, INSERT, DELETE ON project_access TO nodbill_app;
GRANT SELECT, INSERT ON invitation_projects, audit_events TO nodbill_app;
GRANT USAGE ON ALL SEQUENCES IN SCHEMA public TO nodbill_app;

ALTER TABLE organizations ENABLE ROW LEVEL SECURITY;
ALTER TABLE memberships ENABLE ROW LEVEL SECURITY;
ALTER TABLE customers ENABLE ROW LEVEL SECURITY;
ALTER TABLE projects ENABLE ROW LEVEL SECURITY;
ALTER TABLE project_access ENABLE ROW LEVEL SECURITY;
ALTER TABLE invitations ENABLE ROW LEVEL SECURITY;
ALTER TABLE invitation_projects ENABLE ROW LEVEL SECURITY;
ALTER TABLE audit_events ENABLE ROW LEVEL SECURITY;

-- Before an agency is chosen, a person sees only their own memberships and those agencies.
CREATE POLICY own_or_agency ON memberships
  USING (organization_id = app_org() OR (app_org() IS NULL AND user_id = app_user()))
  WITH CHECK (organization_id = app_org());
CREATE POLICY own_or_agency ON organizations
  USING (id = app_org() OR (app_org() IS NULL AND EXISTS (
    SELECT 1 FROM memberships m WHERE m.organization_id = organizations.id AND m.user_id = app_user() AND m.removed_at IS NULL)));

CREATE POLICY agency ON customers USING (organization_id = app_org());
CREATE POLICY agency ON project_access USING (organization_id = app_org());
CREATE POLICY agency ON invitations USING (organization_id = app_org());
CREATE POLICY agency ON invitation_projects USING (organization_id = app_org());
CREATE POLICY agency ON audit_events USING (organization_id = app_org());

-- Projects are stricter: only owners, admins and people added to the project.
CREATE POLICY allowed_people ON projects
  USING (organization_id = app_org() AND EXISTS (
    SELECT 1 FROM memberships m
    WHERE m.organization_id = projects.organization_id AND m.user_id = app_user() AND m.removed_at IS NULL
      AND (m.role IN ('Owner', 'Admin') OR EXISTS (
        SELECT 1 FROM project_access a WHERE a.project_id = projects.id AND a.membership_id = m.id))))
  WITH CHECK (organization_id = app_org());
