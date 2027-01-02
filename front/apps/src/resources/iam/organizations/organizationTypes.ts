export const ORGANIZATION_TYPES = {
  company: 1,
  individual: 2,
} as const

export const ORGANIZATION_QUERY_PARAMS = {
  code: 'Code',
  id: 'Id',
  includeInactive: 'IncludeInactive',
  isActive: 'IsActive',
  name: 'Name',
  organizationId: 'OrganizationId',
  pageNumber: 'PageNumber',
  pageSize: 'PageSize',
  search: 'Search',
  take: 'Take',
  countryLkpId: 'CountryLkpId',
} as const

export const ORGANIZATION_REQUEST_FIELDS = {
  code: 'Code',
  countryLkpId: 'CountryLkpId',
  defaultLanguage: 'DefaultLanguage',
  description: 'Description',
  isActive: 'IsActive',
  name: 'Name',
  type: 'Type',
  user: 'User',
  userEmail: 'Email',
  userName: 'Name',
  userPassword: 'Password',
} as const

export type OrganizationDto = {
  id: string
  countryLkpId: string
  type: number
  code: string
  name: string
  description: string | null
  defaultLanguage: string
  isActive: boolean
}

export type OrganizationLookupDto = {
  id: string
  code: string
  name: string
  isActive: boolean
}

export type OrganizationCreateForm = {
  code: string
  defaultLanguage: string
  description: string
  name: string
  type: number
  userEmail: string
  userName: string
  userPassword: string
}

export type OrganizationCreateRequest = {
  Type: number
  Name: string
  Code: string
  Description: string
  DefaultLanguage: string
  User: {
    Name: string
    Email: string
    Password: string
  }
}

export type OrganizationUpdateRequest = {
  CountryLkpId: string
  Name: string
  Description: string
  IsActive: boolean
  DefaultLanguage: string
}

export type OrganizationCodeUpdateRequest = {
  Code: string
}

export const ORGANIZATION_TYPE_OPTIONS = [
  {
    labelKey: 'features.iam.enums.organizationType.company',
    value: String(ORGANIZATION_TYPES.company),
  },
  {
    labelKey: 'features.iam.enums.organizationType.individual',
    value: String(ORGANIZATION_TYPES.individual),
  },
] as const
