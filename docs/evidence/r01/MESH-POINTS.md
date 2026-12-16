# Lighting surfaces · per-point results

[Experiment and interpretation](../../research/KF-RESEARCH-01-INDOOR.md) · `20261216T055002Z-r01-mesh-points`. All measurements are metres. The winding controls use absolute world Y. Each inactive test quad is 5 m above the specified reference position. An upward-facing quad admits only the downward ray. A downward-facing quad admits only the upward ray. A dash means no hit or no candidate. The final column checks that the temporary objects and layer colliders have gone.

| Area | Layer | Up face ↑ | Up face ↓ | Down face ↑ | Down face ↓ | Points | Hits | Box only | Removed |
|---|---|---|---|---|---|---|---|---|---|
| palace | 28 | — | 6.3000 | 6.3000 | — | 5 | 5 | 0 | yes |
| tavern | 28 | — | 5.0000 | 5.0000 | — | 6 | 6 | 0 | yes |
| vordakai | 28 | — | 3.0200 | 3.0200 | — | 1 | 1 | 0 | yes |
| staglord | 28 | — | 5.1800 | 5.1800 | — | 90 | 89 | 1 | yes |
| caves | 28 | — | 13.9200 | 13.9200 | — | 4 | 0 | 0 | yes |

X, Z and floor Y are world coordinates. The remaining heights are relative to the independently sampled floor. The box is only a broad filter. The upward and downward ray columns record the actual intersections. No hit means no measured limit. SI identifies Stag Lord indoor bins, distinct from the outdoor SL1 control. No generated gameplay data.

| Point | X | Z | Floor Y | Object | Source | Box min | Box max | Ray ↑ | Ray ↓ | Finding |
|---|---|---|---|---|---|---|---|---|---|---|
| PA1 | -30.4000 | 1.9000 | 1.3000 | FakeObjects/Ceilings/Ceiling_Room7 (1) | MeshCollider | 6.0126 | 6.0126 | 6.0126 | — | hit |
| PA2 | -33.4000 | 21.1000 | 1.3127 | FakeObjects/Ceilings/Ceiling_Room8 (1) | MeshCollider | 3.6499 | 3.6499 | 3.6499 | — | hit |
| PA3 | 12.4000 | -11.3000 | 1.3350 | FakeObjects/Ceilings/Ceiling_Room4 (1) | MeshCollider | 3.4976 | 3.4976 | 3.4976 | — | hit |
| PA4 | 15.8000 | -15.0000 | 1.3000 | FakeObjects/Ceilings/Ceiling_Room4 (1) | MeshCollider | 3.5326 | 3.5326 | 3.5326 | — | hit |
| PA5 | 15.8000 | -8.0000 | 1.3000 | FakeObjects/Ceilings/Ceiling_Room7 (2) | MeshCollider | 8.8326 | 8.8326 | 8.8326 | — | hit |
| TV1 | -11.8000 | 7.4000 | -0.0000 | 1st Floor/FakeObjectsAndBlockers/Ceiling/Quad | MeshCollider | 3.2400 | 3.2400 | 3.2400 | — | hit |
| TV2 | -17.8000 | -12.0000 | -0.0000 | 1st Floor/FakeObjectsAndBlockers/Ceiling/Quad | MeshCollider | 3.2400 | 3.2400 | 3.2400 | — | hit |
| TV3 | -19.5000 | -5.5000 | -0.0000 | 1st Floor/FakeObjectsAndBlockers/Ceiling/Quad | MeshCollider | 3.2400 | 3.2400 | 3.2400 | — | hit |
| TV4 | -15.7000 | 10.3000 | -0.0000 | 1st Floor/FakeObjectsAndBlockers/Ceiling/Quad | MeshCollider | 3.2400 | 3.2400 | 3.2400 | — | hit |
| TV5 | -19.5000 | -2.5000 | 0.0261 | 1st Floor/FakeObjectsAndBlockers/Ceiling/Quad | MeshCollider | 3.2139 | 3.2139 | 3.2139 | — | hit |
| TV6 | -19.5000 | -8.5000 | -0.0000 | 1st Floor/FakeObjectsAndBlockers/Ceiling/Quad | MeshCollider | 3.2400 | 3.2400 | 3.2400 | — | hit |
| VT6 | -5.5000 | -61.9000 | -1.9792 | LightmapSetup/FakeObjects/Ceilings/RoomNine | MeshCollider | 6.1783 | 6.1783 | 6.1783 | — | hit |
| SI001 | -111.7330 | 16.9280 | 1.9584 | LightStatic/Ceiling | MeshRenderer | 3.4117 | 5.1534 | 3.4750 | — | hit |
| SI002 | -110.2000 | 18.6620 | 1.9365 | LightStatic/Ceiling | MeshRenderer | 3.4337 | 5.1754 | 3.4971 | — | hit |
| SI003 | -107.0670 | 17.6620 | 1.9365 | LightStatic/Ceiling | MeshRenderer | 3.4336 | 5.1753 | 3.4970 | — | hit |
| SI004 | -105.6000 | 17.4620 | 1.9366 | LightStatic/Ceiling | MeshRenderer | 3.4336 | 5.1753 | 3.4969 | — | hit |
| SI005 | -116.4000 | 20.4620 | 1.9874 | LightStatic/Ceiling | MeshRenderer | 3.3828 | 5.1245 | 3.4465 | — | hit |
| SI006 | -114.3330 | 20.4620 | 1.9362 | LightStatic/Ceiling | MeshRenderer | 3.4340 | 5.1757 | 3.4977 | — | hit |
| SI007 | -114.3330 | 22.8620 | 1.9942 | LightStatic/Ceiling | MeshRenderer | 3.3759 | 5.1177 | 3.4395 | — | hit |
| SI008 | -110.2350 | 19.6660 | 1.9367 | LightStatic/Ceiling | MeshRenderer | 3.4334 | 5.1751 | 3.4965 | — | hit |
| SI009 | -106.9330 | 21.3950 | 1.9369 | LightStatic/Ceiling | MeshRenderer | 3.4332 | 5.1749 | 3.4961 | — | hit |
| SI010 | -108.6000 | 22.5950 | 2.0073 | LightStatic/Ceiling | MeshRenderer | 3.3629 | 5.1046 | 3.4263 | — | hit |
| SI011 | -104.0000 | 22.4620 | 1.9338 | LightStatic/Ceiling | MeshRenderer | 3.4363 | 5.1780 | 3.5023 | — | hit |
| SI012 | -101.8670 | 23.5280 | 1.9364 | LightStatic/Ceiling | MeshRenderer | 3.4338 | 5.1755 | 3.4973 | — | hit |
| SI013 | -102.5330 | 19.7950 | 1.7907 | LightStatic/Ceiling | MeshRenderer | 3.5795 | 5.3212 | 3.7887 | — | hit |
| SI014 | -98.2000 | 18.8620 | 1.9082 | LightStatic/Ceiling | MeshRenderer | 3.4619 | 5.2036 | 3.5535 | — | hit |
| SI015 | -98.8000 | 23.5280 | 1.9340 | LightStatic/Ceiling | MeshRenderer | 3.4361 | 5.1778 | 3.5020 | — | hit |
| SI016 | -100.5330 | 21.7280 | 1.9484 | LightStatic/Ceiling | MeshRenderer | 3.4217 | 5.1634 | 3.4887 | — | hit |
| SI017 | -115.7330 | 24.3280 | 2.0847 | LightStatic/Ceiling | MeshRenderer | 3.2854 | 5.0271 | 3.3487 | — | hit |
| SI018 | -111.6000 | 24.7950 | 1.9361 | LightStatic/Ceiling | MeshRenderer | 3.4340 | 5.1758 | 3.4978 | — | hit |
| SI019 | -114.2000 | 24.9280 | 1.9992 | LightStatic/Ceiling | MeshRenderer | 3.3709 | 5.1126 | 3.4343 | — | hit |
| SI020 | -107.6670 | 25.2620 | 1.9362 | LightStatic/Ceiling | MeshRenderer | 3.4339 | 5.1756 | 3.4975 | — | hit |
| SI021 | -106.3330 | 28.7280 | 1.9365 | LightStatic/Ceiling | MeshRenderer | 3.4336 | 5.1753 | 3.4969 | — | hit |
| SI022 | -105.6000 | 25.2620 | 1.9364 | LightStatic/Ceiling | MeshRenderer | 3.4337 | 5.1755 | 3.4972 | — | hit |
| SI023 | -103.2000 | 27.4620 | 1.9324 | LightStatic/Ceiling | MeshRenderer | 3.4377 | 5.1795 | 3.5052 | — | hit |
| SI024 | -102.3330 | 25.1280 | 1.9487 | LightStatic/Ceiling | MeshRenderer | 3.4214 | 5.1632 | 3.4890 | — | hit |
| SI025 | -105.8000 | 28.7280 | 1.9365 | LightStatic/Ceiling | MeshRenderer | 3.4336 | 5.1753 | 3.4970 | — | hit |
| SI026 | -100.5330 | 26.2620 | 1.9488 | LightStatic/Ceiling | MeshRenderer | 3.4213 | 5.1631 | 3.4885 | — | hit |
| SI027 | -99.4000 | 27.5280 | 1.9482 | LightStatic/Ceiling | MeshRenderer | 3.4219 | 5.1636 | 3.4891 | — | hit |
| SI028 | -112.0670 | 30.9950 | 1.9454 | LightStatic/Ceiling | MeshRenderer | 3.4248 | 5.1665 | 3.4881 | — | hit |
| SI029 | -111.6000 | 32.0620 | 1.9453 | LightStatic/Ceiling | MeshRenderer | 3.4248 | 5.1666 | 3.4882 | — | hit |
| SI030 | -112.0000 | 33.0620 | 1.9453 | LightStatic/Ceiling | MeshRenderer | 3.4248 | 5.1666 | 3.4882 | — | hit |
| SI031 | -106.3330 | 30.9950 | 1.9600 | LightStatic/Ceiling | MeshRenderer | 3.4101 | 5.1519 | 3.4735 | — | hit |
| SI032 | -108.2000 | 32.8620 | 1.9452 | LightStatic/Ceiling | MeshRenderer | 3.4250 | 5.1667 | 3.4883 | — | hit |
| SI033 | -105.2000 | 33.5950 | 1.9600 | LightStatic/Ceiling | MeshRenderer | 3.4101 | 5.1519 | 3.4734 | — | hit |
| SI034 | -104.6000 | 32.0620 | 2.0053 | LightStatic/Ceiling | MeshRenderer | 3.3649 | 5.1066 | 3.4265 | — | hit |
| SI035 | -101.9330 | 30.8620 | 1.9923 | LightStatic/Ceiling | MeshRenderer | 3.3778 | 5.1196 | 3.3854 | — | hit |
| SI036 | -101.8670 | 32.9950 | 1.9489 | LightStatic/Ceiling | MeshRenderer | 3.4213 | 5.1630 | 3.4879 | — | hit |
| SI037 | -98.9330 | 30.7950 | 1.9882 | LightStatic/Ceiling | MeshRenderer | 3.3820 | 5.1237 | 3.3937 | — | hit |
| SI038 | -97.1330 | 32.3280 | 1.9637 | LightStatic/Ceiling | MeshRenderer | 3.4065 | 5.1482 | 3.4707 | — | hit |
| SI039 | -99.2000 | 33.1950 | 1.9486 | LightStatic/Ceiling | MeshRenderer | 3.4215 | 5.1633 | 3.4876 | — | hit |
| SI040 | -111.4000 | 34.2620 | 1.9365 | LightStatic/Ceiling | MeshRenderer | 3.4336 | 5.1753 | 3.4969 | — | hit |
| SI041 | -112.4000 | 38.5950 | 1.0082 | LightStatic/Ceiling | MeshRenderer | 4.3619 | 6.1036 | 5.3535 | — | hit |
| SI042 | -106.4000 | 35.4620 | 1.9366 | LightStatic/Ceiling | MeshRenderer | 3.4336 | 5.1753 | 3.4969 | — | hit |
| SI043 | -106.4000 | 38.5950 | 1.0082 | LightStatic/Ceiling | MeshRenderer | 4.3620 | 6.1037 | 5.3537 | — | hit |
| SI044 | -105.6000 | 35.5280 | 1.9366 | LightStatic/Ceiling | MeshRenderer | 3.4336 | 5.1753 | 3.4969 | — | hit |
| SI045 | -101.2000 | 38.1280 | 1.6555 | LightStatic/Ceiling | MeshRenderer | 3.7146 | 5.4563 | 4.7086 | — | hit |
| SI046 | -102.5330 | 38.5950 | 1.0072 | LightStatic/Ceiling | MeshRenderer | 4.3629 | 6.1046 | 5.3555 | — | hit |
| SI047 | -103.7330 | 38.3950 | 1.0582 | LightStatic/Ceiling | MeshRenderer | 4.3119 | 6.0537 | 5.2536 | — | hit |
| SI048 | -100.6000 | 36.9950 | 1.9885 | LightStatic/Ceiling | MeshRenderer | 3.3816 | 5.1233 | — | — | box only |
| SI049 | -97.1330 | 34.4620 | 1.9745 | LightStatic/Ceiling | MeshRenderer | 3.3957 | 5.1374 | 3.4211 | — | hit |
| SI050 | -100.0670 | 38.2620 | 1.4334 | LightStatic/Ceiling | MeshRenderer | 3.9367 | 5.6784 | 4.9304 | — | hit |
| SI051 | -98.0670 | 38.5950 | 1.0074 | LightStatic/Ceiling | MeshRenderer | 4.3627 | 6.1045 | 5.3552 | — | hit |
| SI052 | -112.0000 | 43.3950 | 1.0082 | LightStatic/Ceiling | MeshRenderer | 4.3619 | 6.1036 | 5.3536 | — | hit |
| SI053 | -111.5330 | 43.5280 | 1.0582 | LightStatic/Ceiling | MeshRenderer | 4.3119 | 6.0537 | 5.2536 | — | hit |
| SI054 | -109.7330 | 40.4620 | 1.0082 | LightStatic/Ceiling | MeshRenderer | 4.3619 | 6.1036 | 5.3535 | — | hit |
| SI055 | -108.2000 | 42.5280 | 1.0082 | LightStatic/Ceiling | MeshRenderer | 4.3619 | 6.1036 | 5.3535 | — | hit |
| SI056 | -105.4000 | 41.8620 | 1.0082 | LightStatic/Ceiling | MeshRenderer | 4.3619 | 6.1036 | 5.3535 | — | hit |
| SI057 | -101.6000 | 41.0620 | 1.0082 | LightStatic/Ceiling | MeshRenderer | 4.3619 | 6.1036 | 5.3535 | — | hit |
| SI058 | -99.3330 | 42.1280 | 1.0082 | LightStatic/Ceiling | MeshRenderer | 4.3619 | 6.1036 | 5.3535 | — | hit |
| SI059 | -111.7330 | 45.5280 | 1.0582 | LightStatic/Ceiling | MeshRenderer | 4.3119 | 6.0537 | 5.2536 | — | hit |
| SI060 | -111.4000 | 44.9280 | 1.0582 | LightStatic/Ceiling | MeshRenderer | 4.3119 | 6.0537 | 5.2536 | — | hit |
| SI061 | -111.2670 | 47.9950 | 1.0582 | LightStatic/Ceiling | MeshRenderer | 4.3119 | 6.0537 | 5.2536 | — | hit |
| SI062 | -107.6670 | 45.9950 | 1.0200 | LightStatic/Ceiling | MeshRenderer | 4.3501 | 6.0918 | 5.3418 | — | hit |
| SI063 | -102.0670 | 47.8620 | 1.0082 | LightStatic/Ceiling | MeshRenderer | 4.3619 | 6.1036 | 5.3535 | — | hit |
| SI064 | -104.7330 | 45.9950 | 1.0082 | LightStatic/Ceiling | MeshRenderer | 4.3619 | 6.1036 | 5.3535 | — | hit |
| SI065 | -103.4670 | 44.3950 | 1.0582 | LightStatic/Ceiling | MeshRenderer | 4.3119 | 6.0537 | 5.2536 | — | hit |
| SI066 | -104.9330 | 48.3280 | 1.0082 | LightStatic/Ceiling | MeshRenderer | 4.3619 | 6.1036 | 5.3535 | — | hit |
| SI067 | -98.6670 | 46.7280 | 1.0621 | LightStatic/Ceiling | MeshRenderer | 4.3081 | 6.0498 | 5.2459 | — | hit |
| SI068 | -99.8670 | 45.1950 | 1.0082 | LightStatic/Ceiling | MeshRenderer | 4.3619 | 6.1036 | 5.3535 | — | hit |
| SI069 | -112.2500 | 15.9500 | 1.9422 | LightStatic/Ceiling | MeshRenderer | 3.4279 | 5.1696 | 3.4856 | — | hit |
| SI070 | -111.2500 | 15.9500 | 1.9623 | LightStatic/Ceiling | MeshRenderer | 3.4078 | 5.1496 | 3.4454 | — | hit |
| SI071 | -108.7500 | 15.9500 | 1.9442 | LightStatic/Ceiling | MeshRenderer | 3.4259 | 5.1676 | 3.4815 | — | hit |
| SI072 | -105.7500 | 15.9500 | 1.9366 | LightStatic/Ceiling | MeshRenderer | 3.4336 | 5.1753 | 3.4969 | — | hit |
| SI073 | -103.2500 | 18.9500 | 1.9358 | LightStatic/Ceiling | MeshRenderer | 3.4343 | 5.1760 | 3.4984 | — | hit |
| SI074 | -97.7500 | 18.9500 | 1.7873 | LightStatic/Ceiling | MeshRenderer | 3.5828 | 5.3245 | 3.7953 | — | hit |
| SI075 | -97.7500 | 19.4500 | 1.9315 | LightStatic/Ceiling | MeshRenderer | 3.4386 | 5.1803 | 3.5069 | — | hit |
| SI076 | -117.2500 | 19.9500 | 1.9361 | LightStatic/Ceiling | MeshRenderer | 3.4340 | 5.1757 | 3.4978 | — | hit |
| SI077 | -105.7500 | 20.4500 | 1.9378 | LightStatic/Ceiling | MeshRenderer | 3.4323 | 5.1740 | 3.4944 | — | hit |
| SI078 | -111.2500 | 21.9500 | 1.9362 | LightStatic/Ceiling | MeshRenderer | 3.4340 | 5.1757 | 3.4977 | — | hit |
| SI079 | -97.7500 | 21.9500 | 1.9323 | LightStatic/Ceiling | MeshRenderer | 3.4378 | 5.1795 | 3.5054 | — | hit |
| SI080 | -115.2500 | 24.9500 | 1.9367 | LightStatic/Ceiling | MeshRenderer | 3.4335 | 5.1752 | 3.4967 | — | hit |
| SI081 | -97.7500 | 24.9500 | 1.9351 | LightStatic/Ceiling | MeshRenderer | 3.4350 | 5.1767 | 3.4997 | — | hit |
| SI082 | -97.7500 | 27.4500 | 1.9326 | LightStatic/Ceiling | MeshRenderer | 3.4375 | 5.1793 | 3.5048 | — | hit |
| SI083 | -112.2500 | 35.4500 | 1.9365 | LightStatic/Ceiling | MeshRenderer | 3.4336 | 5.1753 | 3.4969 | — | hit |
| SI084 | -111.2500 | 35.4500 | 1.9366 | LightStatic/Ceiling | MeshRenderer | 3.4336 | 5.1753 | 3.4969 | — | hit |
| SI085 | -97.7500 | 35.4500 | 1.9324 | LightStatic/Ceiling | MeshRenderer | 3.4377 | 5.1795 | 3.5052 | — | hit |
| SI086 | -97.7500 | 40.9500 | 1.0082 | LightStatic/Ceiling | MeshRenderer | 4.3619 | 6.1036 | 5.3535 | — | hit |
| SI087 | -97.7500 | 43.9500 | 1.0082 | LightStatic/Ceiling | MeshRenderer | 4.3619 | 6.1036 | 5.3535 | — | hit |
| SI088 | -112.7500 | 46.4500 | 1.0595 | LightStatic/Ceiling | MeshRenderer | 4.3107 | 6.0524 | 5.2511 | — | hit |
| SI089 | -108.7500 | 46.4500 | 1.0580 | LightStatic/Ceiling | MeshRenderer | 4.3121 | 6.0538 | 5.2539 | — | hit |
| SI090 | -97.7500 | 46.4500 | 1.0537 | LightStatic/Ceiling | MeshRenderer | 4.3165 | 6.0582 | 5.2627 | — | hit |
| OS1 | -20.0000 | 20.3000 | 8.9223 | — | — | — | — | — | — | none |
| OS2 | -37.4000 | 64.3000 | 22.2599 | — | — | — | — | — | — | none |
| OS3 | 33.0000 | -41.4000 | 17.4052 | — | — | — | — | — | — | none |
| OS4 | -46.0000 | 30.0000 | 8.4351 | — | — | — | — | — | — | none |
