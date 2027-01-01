import { useEffect, useMemo, useState, type PropsWithChildren } from 'react'
import { createBrowserRouter, createRoutesFromElements, Navigate, Route, RouterProvider } from 'react-router-dom'

import { AuthProvider, useAuth } from '../auth/AuthProvider'
import { LookupListPage } from '../resources/shared/lookups/LookupListPage'
import { LookupViewPage } from '../resources/shared/lookups/LookupViewPage'
import { LookupEditPage } from '../resources/shared/lookups/LookupEditPage'
import { LoginPage } from '../auth/LoginPage'
import { EmailCreatePage } from '../resources/courier/emails/EmailCreatePage'
import { EmailListPage } from '../resources/courier/emails/EmailListPage'
import { EmailViewPage } from '../resources/courier/emails/EmailViewPage'
import { NotificationListPage } from '../resources/courier/notifications/NotificationListPage'
import { TemplateEditPage } from '../resources/courier/templates/TemplateEditPage'
import { TemplateListPage } from '../resources/courier/templates/TemplateListPage'
import { AuditLogListPage } from '../resources/sentinel/audit-logs/AuditLogListPage'
import { AuditLogViewPage } from '../resources/sentinel/audit-logs/AuditLogViewPage'
import { SystemLogListPage } from '../resources/sentinel/system-logs/SystemLogListPage'
import { SystemLogViewPage } from '../resources/sentinel/system-logs/SystemLogViewPage'
import { OrganizationEditPage } from '../resources/iam/organizations/OrganizationEditPage'
import { OrganizationListPage } from '../resources/iam/organizations/OrganizationListPage'
import { OrganizationProfilePage } from '../resources/iam/organizations/OrganizationProfilePage'
import { OrganizationViewPage } from '../resources/iam/organizations/OrganizationViewPage'
import { PublicOrganizationCreatePage } from '../resources/iam/organizations/PublicOrganizationCreatePage'
import { ParameterEditPage } from '../resources/iam/parameters/ParameterEditPage'
import { ParameterListPage } from '../resources/iam/parameters/ParameterListPage'
import { ParameterSettingsPage } from '../resources/iam/parameters/ParameterSettingsPage'
import { PermissionListPage } from '../resources/iam/permissions/PermissionListPage'
import { RoleEditPage } from '../resources/iam/roles/RoleEditPage'
import { RoleListPage } from '../resources/iam/roles/RoleListPage'
import { UserAccessPage } from '../resources/iam/user-access/UserAccessPage'
import { UserEditPage } from '../resources/iam/users/UserEditPage'
import { UserListPage } from '../resources/iam/users/UserListPage'
import { UserViewPage } from '../resources/iam/users/UserViewPage'
import { ToastProvider } from './ToastProvider'
import { AppLayout } from './AppShell'
import { UserAccountPage } from './UserAccountPage'
import { createTranslate, I18nContext, LocaleContext, resolveLocale, useTranslate } from './i18n/i18n'
import { APP_ROUTES } from './routes'

function createAppRouter() {
  return createBrowserRouter(createRoutesFromElements(<>
              <Route path={APP_ROUTES.login} element={<LoginPage />} />
              <Route path={APP_ROUTES.registerOrganization} element={<PublicOrganizationCreatePage />} />
              <Route element={<AppLayout />}>
                <Route index element={<DashboardPage />} />
                <Route path={APP_ROUTES.lookups.slice(1)} element={<LookupListPage />} />
                <Route path="lookups/:id/show" element={<LookupViewPage />} />
                <Route path="lookups/:id" element={<LookupEditPage />} />
                <Route path={APP_ROUTES.lookupCreate.slice(1)} element={<LookupEditPage />} />
                <Route path={APP_ROUTES.organizationProfile.slice(1)} element={<OrganizationProfilePage />} />
                <Route path={APP_ROUTES.organizationSettings.slice(1)} element={<ParameterSettingsPage owner="organization" />} />
                <Route path={APP_ROUTES.organizations.slice(1)} element={<OrganizationListPage />} />
                <Route path="organizations/:id" element={<OrganizationEditPage />} />
                <Route path="organizations/:id/show" element={<OrganizationViewPage />} />
                <Route path={APP_ROUTES.users.slice(1)} element={<UserListPage />} />
                <Route path="users/create" element={<UserEditPage />} />
                <Route path="users/:id" element={<UserEditPage />} />
                <Route path="users/:id/show" element={<UserViewPage />} />
                <Route path="user-profile/:section" element={<UserAccountPage />} />
                <Route path={APP_ROUTES.userProfileBase.slice(1)} element={<Navigate to={APP_ROUTES.userProfile} replace />} />
                <Route
                  path={APP_ROUTES.userSettings.slice(1)}
                  element={<Navigate to={APP_ROUTES.userProfileSection('settings')} replace />}
                />
                <Route path={APP_ROUTES.auditLogs.slice(1)} element={<AuditLogListPage />} />
                <Route path="audit-logs/:id/show" element={<AuditLogViewPage />} />
                <Route path={APP_ROUTES.emails.slice(1)} element={<EmailListPage />} />
                <Route path="emails/create" element={<EmailCreatePage />} />
                <Route path="emails/:id/show" element={<EmailViewPage />} />
                <Route path={APP_ROUTES.notifications.slice(1)} element={<NotificationListPage />} />
                <Route
                  path={APP_ROUTES.userPreferences.slice(1)}
                  element={<Navigate to={APP_ROUTES.userProfileSection('communication')} replace />}
                />
                <Route path={APP_ROUTES.templates.slice(1)} element={<TemplateListPage />} />
                <Route path="templates/create" element={<TemplateEditPage />} />
                <Route path="templates/:id" element={<TemplateEditPage />} />
                <Route path={APP_ROUTES.systemLogs.slice(1)} element={<SystemLogListPage />} />
                <Route path="system-logs/:id/show" element={<SystemLogViewPage />} />
                <Route path={APP_ROUTES.roles.slice(1)} element={<RoleListPage />} />
                <Route path="roles/create" element={<RoleEditPage />} />
                <Route path="roles/:id" element={<RoleEditPage />} />
                <Route path={APP_ROUTES.userAccess.slice(1)} element={<UserAccessPage />} />
                <Route path={APP_ROUTES.parameters.slice(1)} element={<ParameterListPage />} />
                <Route path="parameters/:id" element={<ParameterEditPage />} />
                <Route path={APP_ROUTES.permissions.slice(1)} element={<PermissionListPage />} />
                <Route path="*" element={<Navigate to={APP_ROUTES.dashboard} replace />} />
              </Route>
</>))
}

function App() {
  const [router] = useState(createAppRouter)
  return (
    <AuthProvider>
      <UserLanguageProvider>
        <ToastProvider>
          <RouterProvider router={router} />
        </ToastProvider>
      </UserLanguageProvider>
    </AuthProvider>
  )
}

function UserLanguageProvider({ children }: PropsWithChildren) {
  const { isAuthenticated, user } = useAuth()
  const locale = resolveLocale(isAuthenticated ? user?.language : undefined)
  const translate = useMemo(() => createTranslate(locale), [locale])

  useEffect(() => {
    document.documentElement.lang = locale
  }, [locale])

  return (
    <LocaleContext.Provider value={locale}>
      <I18nContext.Provider value={translate}>{children}</I18nContext.Provider>
    </LocaleContext.Provider>
  )
}

function DashboardPage() {
  const t = useTranslate()

  return (
    <main className="page">
      <h1 className="page-title">{t('app.dashboard.title')}</h1>
      <p className="page-subtitle">{t('app.dashboard.subtitle')}</p>
    </main>
  )
}

export default App
