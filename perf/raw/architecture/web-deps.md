# Frontend module dependency graph (SIGAO-3/src)

230 modules, 1200 local import edges. Source: `web-deps.json` (dependency-cruiser 16.10.4).

## Cross-folder edges (from → to : imports)

| from | to | n |
|---|---|---:|
| app/dao | components/ui | 152 |
| components/shared | components/ui | 93 |
| app/dao | lib | 78 |
| components/shared | lib | 68 |
| app/dao | stores | 55 |
| components/ui | lib | 33 |
| app/dao | components/shared | 28 |
| stores | lib | 26 |
| app/dao | hooks | 23 |
| app/projects-cadres | components/ui | 22 |
| components/shared | hooks | 19 |
| app/users | components/ui | 18 |
| app/dashboard | components/ui | 17 |
| components/layout | components/ui | 16 |
| lib | models | 15 |
| app/dashboard | lib | 15 |
| components/admin | components/ui | 14 |
| app/daos | components/ui | 11 |
| components/admin | lib | 11 |
| app/users | hooks | 11 |
| components/auth | components/ui | 10 |
| hooks | lib | 10 |
| components/shared | stores | 10 |
| app/dashboard | stores | 10 |
| app/projects-cadres | stores | 9 |
| app/api | lib | 8 |
| app/users | lib | 8 |
| components/layout | stores | 7 |
| app/dashboard | components/shared | 7 |
| app/profile | components/ui | 7 |
| app/users | stores | 7 |
| app/overview | components/ui | 6 |
| app/projects-cadres | lib | 6 |
| app/reports | components/ui | 6 |
| app/reports | lib | 6 |
| components/layout | lib | 5 |
| app/daos | stores | 5 |
| app/dashboard | components/admin | 5 |
| app/overview | stores | 5 |
| models | lib | 4 |
| app/daos | lib | 4 |
| app/overview | lib | 4 |
| app/projects-cadres | hooks | 4 |
| app/reports | stores | 4 |
| components/shared | models | 4 |
| stores | models | 3 |
| app/dao | models | 3 |
| hooks | stores | 3 |
| components/admin | stores | 3 |
| app | components/ui | 3 |
| app/profile | stores | 3 |
| app/projects-cadres | components/shared | 3 |
| app/unauthorized | components/ui | 3 |
| app/change-password | components/ui | 2 |
| app/change-password | hooks | 2 |
| components/auth | hooks | 2 |
| hooks | components/ui | 2 |
| lib | hooks | 2 |
| app/dao | components/layout | 2 |
| components/layout | components/shared | 2 |
| app/daos | hooks | 2 |
| components/admin | components/shared | 2 |
| app/dashboard | hooks | 2 |
| app/forgot-password | components/ui | 2 |
| app/forgot-password | hooks | 2 |
| components/auth | lib | 2 |
| app | components/shared | 2 |
| app | lib | 2 |
| components/layout | hooks | 2 |
| app/logout | components/ui | 2 |
| app/overview | hooks | 2 |
| app/reset-password | components/ui | 2 |
| app/reset-password | hooks | 2 |
| app/session-expired | components/ui | 2 |
| components/admin | hooks | 2 |
| hooks | models | 2 |
| app/change-password | components/auth | 1 |
| app/change-password | lib | 1 |
| app/change-password | models | 1 |
| app/change-password | stores | 1 |
| lib | types | 1 |
| lib | stores | 1 |
| types | lib | 1 |
| types | models | 1 |
| hooks | components/shared | 1 |
| lib | components/ui | 1 |
| app/daos | components/layout | 1 |
| app/daos | components/shared | 1 |
| app/daos | models | 1 |
| app/dashboard | components/layout | 1 |
| app/forgot-password | components/auth | 1 |
| app/forgot-password | lib | 1 |
| app/forgot-password | models | 1 |
| app | components/auth | 1 |
| app | components/layout | 1 |
| components/auth | stores | 1 |
| components/ui | hooks | 1 |
| app/login | components/layout | 1 |
| app/login | components/ui | 1 |
| app/login | stores | 1 |
| app/logout | stores | 1 |
| app/overview | components/layout | 1 |
| app | stores | 1 |
| app/profile | components/layout | 1 |
| app/profile | hooks | 1 |
| app/projects-cadres | components/layout | 1 |
| app/reports | components/layout | 1 |
| app/reports | components/shared | 1 |
| app/reports | hooks | 1 |
| app/reset-password | components/auth | 1 |
| app/reset-password | lib | 1 |
| app/reset-password | models | 1 |
| app/reset-password | stores | 1 |
| app/session-expired | stores | 1 |
| app/users | components/layout | 1 |
| app/users | components/admin | 1 |
| components/admin | models | 1 |

## Import cycles (27)

- `src/lib/types.ts` → `src/models/user.ts`
- `src/lib/document-ownership-context.tsx` → `src/lib/types.ts`
- `src/lib/document-upload-types.ts` → `src/lib/types.ts`
- `src/stores/auth-store.ts` → `src/stores/project-master-store.ts`
- `src/lib/document-category-mapping.ts` → `src/lib/types.ts`
- `src/lib/types.ts` → `src/models/project.ts`
- `src/lib/types.ts` → `src/models/project-master.ts`
- `src/lib/types.ts` → `src/models/notification.ts`
- `src/stores/auth-store.ts` → `src/stores/project-store.ts`
- `src/lib/types.ts` → `src/types/project-store.ts`
- `src/lib/types.ts` → `src/types/project-store.ts` → `src/models/project.ts`
- `src/lib/types.ts` → `src/models/password.ts` → `src/models/user.ts`
- `src/lib/document-ownership-context.tsx` → `src/stores/auth-store.ts` → `src/lib/types.ts`
- `src/lib/document-upload-types.ts` → `src/models/project.ts` → `src/lib/types.ts`
- `src/lib/data.ts` → `src/lib/types.ts` → `src/lib/document-ownership-context.tsx` → `src/stores/auth-store.ts` → `src/stores/notification-store.ts`
- `src/lib/document-ownership-context.tsx` → `src/stores/auth-store.ts` → `src/stores/project-master-store.ts` → `src/models/project-master.ts` → `src/lib/types.ts`
- `src/lib/data.ts` → `src/lib/types.ts` → `src/lib/document-ownership-context.tsx` → `src/stores/auth-store.ts` → `src/stores/division-store.ts`
- `src/lib/data.ts` → `src/lib/types.ts` → `src/lib/document-ownership-context.tsx` → `src/stores/auth-store.ts` → `src/stores/direction-store.ts`
- `src/lib/data.ts` → `src/lib/types.ts` → `src/lib/document-ownership-context.tsx` → `src/stores/auth-store.ts` → `src/stores/project-store.ts`
- `src/lib/document-ownership-context.tsx` → `src/stores/auth-store.ts` → `src/models/password.ts` → `src/models/user.ts` → `src/lib/types.ts`
- `src/lib/document-ownership-context.tsx` → `src/stores/auth-store.ts` → `src/stores/project-store.ts` → `src/models/project.ts` → `src/lib/types.ts`
- `src/lib/data.ts` → `src/lib/types.ts` → `src/lib/document-ownership-context.tsx` → `src/stores/auth-store.ts` → `src/lib/session-bootstrap.ts`
- `src/lib/document-category-mapping.ts` → `src/lib/types.ts` → `src/lib/document-ownership-context.tsx` → `src/stores/auth-store.ts` → `src/stores/project-store.ts`
- `src/lib/data.ts` → `src/lib/types.ts` → `src/lib/document-ownership-context.tsx` → `src/stores/auth-store.ts` → `src/stores/project-master-store.ts`
- `src/lib/document-ownership-context.tsx` → `src/stores/auth-store.ts` → `src/stores/project-store.ts` → `src/lib/form-data-utils.ts` → `src/lib/document-upload-types.ts` → `src/lib/types.ts`
- `src/lib/document-ownership-context.tsx` → `src/stores/auth-store.ts` → `src/lib/password-api-service.ts` → `src/models/password.ts` → `src/models/user.ts` → `src/lib/types.ts`
- `src/lib/document-ownership-context.tsx` → `src/stores/auth-store.ts` → `src/lib/session-bootstrap.ts` → `src/models/password.ts` → `src/models/user.ts` → `src/lib/types.ts`

## Fan-in (most imported local modules)

| imported by | module |
|---:|---|
| 92 | `src/lib/types.ts` |
| 67 | `src/lib/utils.ts` |
| 59 | `src/components/ui/button.tsx` |
| 53 | `src/components/ui/card.tsx` |
| 42 | `src/stores/auth-store.ts` |
| 39 | `src/components/ui/badge.tsx` |
| 32 | `src/components/ui/alert.tsx` |
| 30 | `src/hooks/use-toast.ts` |
| 30 | `src/components/ui/label.tsx` |
| 29 | `src/lib/formatDateTime.ts` |
| 28 | `src/components/ui/skeleton.tsx` |
| 26 | `src/stores/project-store.ts` |
| 26 | `src/lib/organization.ts` |
| 23 | `src/components/ui/dialog.tsx` |
| 22 | `src/stores/direction-store.ts` |
| 21 | `src/lib/api-config.ts` |
| 20 | `src/hooks/useErrorHandler.ts` |
| 18 | `src/models/project.ts` |
| 18 | `src/stores/division-store.ts` |
| 17 | `src/components/ui/input.tsx` |

## Fan-out (modules importing the most local modules)

| imports | module |
|---:|---|
| 39 | `src/app/dao/[id]/components/sm-dao-view.tsx` |
| 37 | `src/components/shared/editable-dao-documents.tsx` |
| 34 | `src/app/dao/[id]/components/st-dao-view.tsx` |
| 30 | `src/app/dao/[id]/components/ce-dao-view.tsx` |
| 28 | `src/app/dao/new/page.tsx` |
| 27 | `src/app/dao/[id]/components/sb-dao-view.tsx` |
| 26 | `src/app/projects-cadres/page.tsx` |
| 25 | `src/app/dao/[id]/components/sor-dao-view.tsx` |
| 25 | `src/app/dao/[id]/components/tp-dao-view.tsx` |
| 24 | `src/app/daos/page.tsx` |
| 21 | `src/app/dao/[id]/components/sm-dao-actions/new-award-actions.tsx` |
| 20 | `src/app/dao/[id]/page.tsx` |
| 20 | `src/app/users/page.tsx` |
| 18 | `src/app/projects-cadres/[id]/page.tsx` |
| 18 | `src/app/reports/page.tsx` |

## Heavy third-party packages: who imports them

