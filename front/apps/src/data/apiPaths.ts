export const API_PATHS = {
  shared: {
    parameters: {
      byId: (id: string | number) => `/api/v1/shared/parameters/${id}`,
      list: '/api/v1/shared/parameters',
      me: '/api/v1/shared/parameters/me',
      myOrganization: '/api/v1/shared/parameters/my-organization',
      override: (id: string | number) => `/api/v1/shared/parameters/${id}/override`,
    },
    lookups: {
      byId: (id: string) => `/api/v1/shared/lookups/${encodeURIComponent(id)}`,
      items: '/api/v1/shared/lookups/items',
      types: '/api/v1/shared/lookups/types',
      list: '/api/v1/shared/lookups',
    },
  },
  courier: {
    emails: {
      byId: (id: string | number) => `/api/v1/emails/${id}`,
      list: '/api/v1/emails',
    },
    notifications: {
      byId: (id: string | number) => `/api/v1/notifications/${id}`,
      list: '/api/v1/notifications',
      read: (id: string | number) => `/api/v1/notifications/${id}/read`,
      unreadCount: '/api/v1/notifications/unread-count',
    },
    templates: {
      byId: (id: string | number) => `/api/v1/templates/${id}`,
      list: '/api/v1/templates',
      translation: (id: string | number, language: string) => `/api/v1/templates/${id}/translations/${encodeURIComponent(language)}`,
      translations: (id: string | number) => `/api/v1/templates/${id}/translations`,
    },
    userPreferences: {
      list: '/api/v1/user-preferences',
    },
  },
  iam: {
    authentication: {
      login: '/api/v1/iam/authentication/login',
    },
    organizations: {
      byId: (id: string | number) => `/api/v1/iam/organizations/${id}`,
      code: (id: string | number) => `/api/v1/iam/organizations/${id}/code`,
      list: '/api/v1/iam/organizations',
      lookup: '/api/v1/iam/organizations/lookup',
      profile: '/api/v1/iam/organizations/profile',
    },
    permissions: {
      byId: (id: string | number) => `/api/v1/iam/permissions/${id}`,
      list: '/api/v1/iam/permissions',
    },
    roles: {
      availablePermissions: (id: string | number) => `/api/v1/iam/roles/${id}/available-permissions`,
      byId: (id: string | number) => `/api/v1/iam/roles/${id}`,
      list: '/api/v1/iam/roles',
      permissionAssign: '/api/v1/iam/roles/permissions/assign',
      permissionUnassign: '/api/v1/iam/roles/permissions/unassign',
      permissions: (id: string | number) => `/api/v1/iam/roles/${id}/permissions`,
    },
    userAccess: {
      availableRoles: (userId: string) => `/api/v1/iam/user-access/users/${userId}/available-roles`,
      roleAssign: '/api/v1/iam/user-access/roles/assign',
      roleUnassign: '/api/v1/iam/user-access/roles/unassign',
      userPermissionCodes: (userId: string) => `/api/v1/iam/user-access/users/${userId}/permission-codes`,
      userPermissions: (userId: string) => `/api/v1/iam/user-access/users/${userId}/permissions`,
      userRoles: (userId: string) => `/api/v1/iam/user-access/users/${userId}/roles`,
    },
    users: {
      byId: (id: string | number) => `/api/v1/iam/users/${id}`,
      list: '/api/v1/iam/users',
      lookup: '/api/v1/iam/users/lookup',
      password: '/api/v1/iam/users/profile/password',
      profile: '/api/v1/iam/users/profile',
    },
  },
  sentinel: {
    auditLogs: {
      byId: (id: string | number) => `/api/v1/sentinel/logs/audit/${id}`,
      list: '/api/v1/sentinel/logs/audit',
    },
    systemLogs: {
      byId: (id: string | number) => `/api/v1/sentinel/logs/system/${id}`,
      list: '/api/v1/sentinel/logs/system',
    },
  },
} as const
