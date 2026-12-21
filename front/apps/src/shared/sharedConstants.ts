export const SHARED_PERMISSIONS = {
  parameters: {
    read: 'shared.parameters.read',
    write: 'shared.parameters.write',
    override: 'shared.parameters.override',
    me: 'shared.parameters.me',
    myOrganization: 'shared.parameters.myorganization',
  },
  lookups: {
    create: 'shared.lookups.create',
    read: 'shared.lookups.read',
    update: 'shared.lookups.update',
  },
} as const
