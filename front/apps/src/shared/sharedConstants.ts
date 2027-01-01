export const SHARED_PERMISSIONS = {
  parameters: {
    read: 'shared.parameters.read',
    write: 'shared.parameters.write',
    override: 'shared.parameters.override',
    me: 'shared.parameters.me',
    myOrganization: 'shared.parameters.myorganization',
  },
  lookups: {
    read: 'shared.lookups.read',
    write: 'shared.lookups.write',
  },
} as const
