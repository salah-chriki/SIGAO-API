# API payloads per role

Direct calls to the .NET API (no Next.js hop), 3 sequential repetitions after one warm-up. Time = curl total, median (min–max).

| role | endpoint | status | bytes | time ms median (min–max) |
|---|---|---:|---:|---|
| ADMIN | `GET /api/auth/validate` | 200 | 496 | 2 (2–2) |
| ADMIN | `GET /api/auth/password-status` | 200 | 156 | 2 (2–2) |
| ADMIN | `GET /api/directions` | 200 | 7342 | 2 (2–2) |
| ADMIN | `GET /api/divisions` | 200 | 15496 | 2 (2–2) |
| ADMIN | `GET /api/users` | 200 | 291744 | 13 (13–13) |
| ADMIN | `GET /api/projects` | 200 | 120953264 | 1921 (1907–2032) |
| ADMIN | `GET /api/projectMasters` | 200 | 2221854 | 46 (46–52) |
| ADMIN | `GET /api/notifications/my-notifications` | 200 | 2 | 2 (2–3) |
| ADMIN | `GET /api/notifications/my-notifications/unread` | 200 | 2 | 2 (2–11) |
| ADMIN | `GET /api/projects/summary` | 200 | 4987503 | 1670 (1667–1850) |
| ADMIN | `GET /api/projects/kpis` | 200 | 1159763 | 30 (30–31) |
| ADMIN | `GET /api/projects/recent-history` | 200 | 2458 | 147 (145–161) |
| SM | `GET /api/auth/validate` | 200 | 727 | 3 (3–3) |
| SM | `GET /api/auth/password-status` | 200 | 159 | 2 (2–2) |
| SM | `GET /api/directions` | 200 | 313 | 2 (2–2) |
| SM | `GET /api/divisions` | 200 | 330 | 2 (2–2) |
| SM | `GET /api/users` | 200 | 14611 | 4 (4–4) |
| SM | `GET /api/projects` | 200 | 9795318 | 223 (196–226) |
| SM | `GET /api/projectMasters` | 200 | 192110 | 9 (9–9) |
| SM | `GET /api/notifications/my-notifications` | 200 | 643868 | 208 (194–212) |
| SM | `GET /api/notifications/my-notifications/unread` | 200 | 584723348 | 821 (780–891) |
| SM | `GET /api/projects/summary` | 200 | 424087 | 176 (168–187) |
| SM | `GET /api/projects/kpis` | 200 | 98748 | 192 (160–205) |
| SM | `GET /api/projects/recent-history` | 200 | 2765 | 329 (314–340) |
| ST | `GET /api/auth/validate` | 200 | 725 | 2 (2–2) |
| ST | `GET /api/auth/password-status` | 200 | 159 | 2 (2–2) |
| ST | `GET /api/directions` | 200 | 313 | 2 (2–2) |
| ST | `GET /api/divisions` | 200 | 317 | 2 (2–2) |
| ST | `GET /api/users` | 200 | 9764 | 4 (4–4) |
| ST | `GET /api/projects` | 200 | 6471361 | 164 (144–777) |
| ST | `GET /api/projectMasters` | 200 | 107169 | 7 (7–8) |
| ST | `GET /api/notifications/my-notifications` | 200 | 295575 | 132 (130–142) |
| ST | `GET /api/notifications/my-notifications/unread` | 200 | 156194885 | 350 (348–366) |
| ST | `GET /api/projects/summary` | 200 | 255783 | 125 (123–135) |
| ST | `GET /api/projects/kpis` | 200 | 59788 | 127 (118–129) |
| ST | `GET /api/projects/recent-history` | 200 | 562 | 290 (281–303) |
| CE | `GET /api/auth/validate` | 200 | 812 | 2 (2–3) |
| CE | `GET /api/auth/password-status` | 200 | 159 | 2 (2–2) |
| CE | `GET /api/directions` | 200 | 313 | 2 (2–2) |
| CE | `GET /api/divisions` | 200 | 391 | 2 (2–2) |
| CE | `GET /api/users` | 200 | 8659 | 4 (4–4) |
| CE | `GET /api/projects` | 200 | 3672512 | 93 (87–94) |
| CE | `GET /api/projectMasters` | 200 | 94819 | 6 (6–6) |
| CE | `GET /api/notifications/my-notifications` | 200 | 46553 | 82 (79–90) |
| CE | `GET /api/notifications/my-notifications/unread` | 200 | 9331782 | 99 (99–112) |
| CE | `GET /api/projects/summary` | 200 | 184400 | 81 (81–90) |
| CE | `GET /api/projects/kpis` | 200 | 43686 | 77 (77–124) |
| CE | `GET /api/projects/recent-history` | 200 | 506 | 231 (227–233) |
