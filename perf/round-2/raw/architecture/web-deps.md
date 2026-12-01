# Frontend module dependency graph (SIGAO-3/src)

318 modules, 1432 local import edges. Source: `web-deps.json` (dependency-cruiser 16.10.4).

## Cross-folder edges (from → to : imports)

| from | to | n |
|---|---|---:|
| app/dao | components/ui | 138 |
| app/dao | lib | 111 |
| components/shared | components/ui | 83 |
| components/shared | lib | 82 |
| app/dao | stores | 56 |
| components/ui | lib | 38 |
| app/dao | hooks | 35 |
| stores | lib | 33 |
| app/dao | test | 25 |
| app/dao | components/shared | 22 |
| app/projects-cadres | components/ui | 22 |
| app/users | components/ui | 20 |
| hooks | lib | 17 |
| components/layout | components/ui | 17 |
| app/dashboard | components/ui | 17 |
| components/shared | hooks | 16 |
| app/dashboard | lib | 16 |
| app/users | hooks | 13 |
| app/dashboard | hooks | 12 |
| app/projects-cadres | stores | 12 |
| app/api | lib | 11 |
| lib | models | 11 |
| components/auth | components/ui | 11 |
| components/shared | stores | 11 |
| components/admin | components/ui | 11 |
| app/daos | components/ui | 10 |
| app/users | stores | 10 |
| app/users | lib | 10 |
| hooks | stores | 9 |
| app/projects-cadres | lib | 9 |
| components/layout | lib | 8 |
| app/dashboard | stores | 8 |
| app/dashboard | components/shared | 8 |
| app/projects-cadres | hooks | 8 |
| app/reports | lib | 8 |
| app/reports | components/ui | 8 |
| components/layout | stores | 7 |
| app/daos | lib | 7 |
| components/admin | lib | 7 |
| app/overview | components/ui | 7 |
| app/profile | components/ui | 7 |
| test | stores | 6 |
| app/daos | stores | 6 |
| app/overview | lib | 5 |
| app/overview | stores | 5 |
| app/projects-cadres | components/shared | 5 |
| models | lib | 4 |
| app/dashboard | components/admin | 4 |
| app/reports | stores | 4 |
| stores | models | 3 |
| app/dao | models | 3 |
| app/daos | hooks | 3 |
| app | components/ui | 3 |
| components/auth | stores | 3 |
| app/login | components/ui | 3 |
| app/profile | stores | 3 |
| app/reports | hooks | 3 |
| app/change-password | hooks | 2 |
| components/auth | hooks | 2 |
| hooks | components/ui | 2 |
| test | lib | 2 |
| app/dao | components/layout | 2 |
| components/layout | components/shared | 2 |
| app/daos | components/shared | 2 |
| app/daos | models | 2 |
| app/forgot-password | hooks | 2 |
| app | components/shared | 2 |
| app | lib | 2 |
| components/auth | lib | 2 |
| components/ui | hooks | 2 |
| components/layout | hooks | 2 |
| app/overview | hooks | 2 |
| app/reports | components/shared | 2 |
| app/reset-password | hooks | 2 |
| app/session-expired | components/ui | 2 |
| app/unauthorized | components/ui | 2 |
| components/admin | hooks | 2 |
| app/api | middleware.ts | 1 |
| app/change-password | components/ui | 1 |
| lib | types | 1 |
| types | lib | 1 |
| types | models | 1 |
| app/change-password | components/auth | 1 |
| app/change-password | lib | 1 |
| app/change-password | models | 1 |
| app/change-password | stores | 1 |
| lib | hooks | 1 |
| lib | components/ui | 1 |
| lib | stores | 1 |
| hooks | components/shared | 1 |
| app/daos | test | 1 |
| app/daos | components/layout | 1 |
| components/admin | components/shared | 1 |
| components/admin | stores | 1 |
| components/ui | components/shared | 1 |
| app/dashboard | components/layout | 1 |
| app/forgot-password | components/ui | 1 |
| app/forgot-password | components/auth | 1 |
| app/forgot-password | lib | 1 |
| app/forgot-password | models | 1 |
| app | components/auth | 1 |
| app | components/layout | 1 |
| app/login | components/layout | 1 |
| app/login | lib | 1 |
| app/login | stores | 1 |
| app/logout | components/ui | 1 |
| app/logout | lib | 1 |
| app/logout | stores | 1 |
| app/overview | components/layout | 1 |
| app | stores | 1 |
| app/profile | components/layout | 1 |
| app/profile | lib | 1 |
| app/profile | hooks | 1 |
| app/projects-cadres | test | 1 |
| app/projects-cadres | components/layout | 1 |
| app/reports | components/layout | 1 |
| app/reset-password | components/ui | 1 |
| app/reset-password | components/auth | 1 |
| app/reset-password | lib | 1 |
| app/reset-password | models | 1 |
| app/reset-password | stores | 1 |
| app/session-expired | stores | 1 |
| app/users | test | 1 |
| app/users | components/shared | 1 |
| app/users | components/layout | 1 |
| app/users | components/admin | 1 |
| components/admin | models | 1 |
| hooks | test | 1 |
| stores | hooks | 1 |
| stores | test | 1 |

## Import cycles (11)

- `src/lib/types.ts` → `src/models/project-master.ts`
- `src/lib/types.ts` → `src/types/project-store.ts`
- `src/lib/document-upload-types.ts` → `src/lib/types.ts`
- `src/lib/types.ts` → `src/models/user.ts`
- `src/lib/types.ts` → `src/models/notification.ts`
- `src/lib/document-category-mapping.ts` → `src/lib/types.ts`
- `src/stores/auth-store.ts` → `src/stores/project-store.ts`
- `src/lib/types.ts` → `src/models/project.ts`
- `src/lib/types.ts` → `src/models/password.ts` → `src/models/user.ts`
- `src/lib/document-upload-types.ts` → `src/models/project.ts` → `src/lib/types.ts`
- `src/lib/types.ts` → `src/types/project-store.ts` → `src/models/project.ts`

## Fan-in (most imported local modules)

| imported by | module |
|---:|---|
| 113 | `src/lib/types.ts` |
| 69 | `src/lib/utils.ts` |
| 60 | `src/components/ui/button.tsx` |
| 56 | `src/stores/auth-store.ts` |
| 43 | `src/components/ui/card.tsx` |
| 39 | `src/lib/organization.ts` |
| 35 | `src/components/ui/loading-skeletons/index.tsx` |
| 31 | `src/stores/direction-store.ts` |
| 30 | `src/components/ui/label.tsx` |
| 29 | `src/hooks/use-toast.ts` |
| 27 | `src/components/ui/alert.tsx` |
| 27 | `src/stores/project-store.ts` |
| 25 | `src/components/ui/badge.tsx` |
| 24 | `src/lib/formatDateTime.ts` |
| 22 | `src/components/ui/input.tsx` |
| 22 | `src/stores/division-store.ts` |
| 19 | `src/lib/api-config.ts` |
| 19 | `src/hooks/useErrorHandler.ts` |
| 17 | `src/stores/project-master-store.ts` |
| 17 | `src/components/ui/dialog.tsx` |

## Fan-out (modules importing the most local modules)

| imports | module |
|---:|---|
| 38 | `src/app/dao/[id]/components/st-dao-view.tsx` |
| 37 | `src/components/shared/editable-dao-documents.tsx` |
| 37 | `src/app/dao/[id]/components/sm-dao-view.tsx` |
| 34 | `src/app/dao/new/page.tsx` |
| 31 | `src/app/projects-cadres/page.tsx` |
| 26 | `src/app/dao/[id]/components/ce-dao-view.tsx` |
| 24 | `src/app/dao/[id]/components/sb-dao-view.tsx` |
| 24 | `src/app/daos/page.tsx` |
| 24 | `src/app/users/page.tsx` |
| 23 | `src/app/reports/page.tsx` |
| 22 | `src/app/dao/[id]/components/sm-dao-actions/new-award-actions.tsx` |
| 21 | `src/app/dao/[id]/page.tsx` |
| 21 | `src/components/shared/dao-documents-v2/documents-section.tsx` |
| 21 | `src/app/dao/[id]/components/sor-dao-view.tsx` |
| 21 | `src/app/dao/[id]/components/tp-dao-view.tsx` |

## Heavy third-party packages: who imports them

