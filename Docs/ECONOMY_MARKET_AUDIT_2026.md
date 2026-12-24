# Catalogue and free-career financial audit — 24.12.2026

Observed source snapshots on this date, not promises of price, availability, or all-Russia averages. Some indexed offers were several weeks old. Prices of completed fictional orders remain untouched; the review found no reason to change the actual price table.

| Original fictional class | Game price ₽ | Primary retail evidence observed |
|---|---:|---|
| 5% cottage cheese, 180 g | 85 | [Perekrestok, Korovka](https://www.perekrestok.ru/product/tvorog-korovka-iz-korenovki-5-180g--3409553) 84.99; [5% range](https://www.perekrestok.ru/catalog/tvorog-5--268C62197) 84.99–99.99 for several comparable packages. |
| Budget USB microphone | 1,999 | [M.Video low-cost desktop/USB category](https://www.mvideo.ru/audiotekhnika-i-dj-oborudovaniye-9/igrovye-mikrofony-8587/f/nastolnaya-podstavka%3Dda) includes 1,999 regular and 1,799 promotional prices. |
| Broadcast microphone kit | 39,900 | [SKIFMUSIC, MV7+](https://skifmusic.ru/product/560425-usb-mikrofon-shure-mv7), listed 37,790 in an older capture; [Dr.Head, MV7+](https://doctorhead.ru/product/shure_mv7_k_black/) 33,890 indexed supplier-stock price. The fictional kit is not the claimed exact real product. |
| Basic Full HD webcam | 6,990 | [Technopark C920](https://spb.technopark.ru/veb-kamery-logitech-hd-pro-c920-chernyy-960-001062/) 7,190, not in stock at the observed moment; [shop's C920E category](https://spb.technopark.ru/veb-kamery/zone_51/) 5,990. |
| Better 4K webcam | 16,990 | [Garage812](https://garage812.com/category/komplektuyushchie-dlya-pk/periferiya/veb-kamery/) listed Link 2 Standard 16,990 promotional (regular 21,890) and Brio 4K 16,490. |
| APS-C capture setup, including camera/lens/mount/capture | 99,900 | [ClickCamera Sony ZV-E10 II + lens](https://clickcamera.ru/product/sony-zv-e10-ii-kit-16-50mm-ii) 81,690. Remaining 18,210 is a fictional allowance for additional capture/mount equipment, not a quoted real bundle price. |
| Creator PC: i5-12400F/5060/16GB/1TB | 119,900 | [GamerComp Core X2](https://gamercomp.shop/products/gpc-pk-core-x2-1177269) regular 119,900/promotional 107,910 for matching class. |
| Performance PC: 7800X3D/5070Ti/32GB/1TB | 327,500 | [GamerComp SHIFT X5](https://gamercomp.shop/products/gpc-pk-shift-x5-188805) regular 327,500/promotional 294,750. |
| Studio Ultra PC: 9800X3D/5080/64GB/2TB | 499,900 | [Fabrika PC](https://fabricapc.ru/product/pk-titan-ryzen-7-9800x3d-plus-rtx-5080-64-gb-2-tb/) 491,670; [MIX PC](https://mixpcshop.ru/catalog/igrovye-kompyutery/17990/) 522,000 promotional, 626,400 regular. |
| Premium Flagship PC: 9950X3D/5090/96GB | 2,049,900 | [DigitalRazor indexed exact class](https://digital-razor.ru/game-computers/detail/?productId=1159524) 2,046,700 (older dynamic product listing); [another same class](https://digital-razor.ru/game-computers/detail/?productId=1159569) 1,900,000; [HYPERPC premium custom 5090 system](https://hyperpc.ru/catalog/computers/3051731) 2,374,500; this is a luxury example, not the minimum 5090-system price. |
| Additional monitor | 6,490 | [Citilink store offer](https://www.citilink.ru/promo/obnovitebiznes/) Digma Progress 22A302F 21.5″ FHD 6,990; [direct monitor catalogue](https://pc4you.ru/catalog/periferiynye_ustroystva/monitory_1/filter/clear/apply/) multiple entry-level displays in roughly the same range. |
| Scene-switch pad | 18,900 | [Chodo compact deck](https://m.chodo.ru/catalog/panel_dlya_strimminga_elgato_stream_desk_mini_10gai9901/) 15,070 for six keys; [ProfiVideo full 15-key](https://www.profivideo.ru/goods-16943.html) 38,175 (older snapshot). The original game's compact pad is an interface convenience; the expensive professional product is only an upper-class comparison. |
| Cosmetic mouse/desk mats | 399–699 / 899–1,599 | [Citilink cloth pad](https://www.citilink.ru/product/kovrik-dlya-myshi-defender-50559-xxl-chernyi-krasnyi-tkan-400h355h3mm-1426969/) 399 at 400×355, [large cloth-mat range](https://www.citilink.ru/catalog/kovriki-dlya-myshi--bolshie-kdm/?p=1) includes prices around 799 for larger models. The game's distinct 110×46 layouts are budget estimates; exact dimensions/prints not independently quoted. |

Initial worn PC/mic/mat and a slot with no camera/switcher/second monitor are ownership states, not merchandise at a false promotional price.

## Model evidence, not actual human play or market revenue

Source domain used for the recorded run: inbound-creator checkpoint aa20915e9856de7ebf3dd83990936825b5cba6de (which inherits presenter-needs and recommendation logic); with the catalogue's separate Studio Ultra checkpoint 7699e9432c9ff123dbb0938095c62a8828a5eb99. .NET 8 managed single-player model, fresh profiles, seeds 13, 209, 887. Reproduce after joining both independent source changes:

    dotnet run --project Assets/StreamerLife/Simulation/Tests~/SimulationSmoke.csproj -c Release -- --organic-career 600 varied 13,209,887 50 --audit-catalog

Also run 150 varied for 30 hours, and 600 talk/quiet/clip/idle for 30 hours. Per episode, modeled active player time includes real seconds of the stream plus 20% preparation. Actions are scripted real model events, not a report of a person's performance: actual chat questions are answered when available, and the "varied" scenario submits genuine game-result calls with mixed wins and occasional severely clipped sound; "talk" uses normal audio and conversation alone. "quiet" and "clip" are actively playing but have persistently misconfigured audio; "idle" leaves its microphone at normal level without participating. The model pays and installs the selected products, withdraws only actual accrued platform funds; maintains hunger/rest, buys at the existing prices. Audit path reserves at least 255 ₽ before equipment purchase. No direct sponsorships or virtual entertainment gains included. Verified all career invariants after each episode.

| Style and elapsed model time | Followers | Peak concurrent viewers across episodes | Active 30-game-day paid members | Equipment already paid | Cash still in wallet |
|---|---:|---:|---:|---:|---:|
| Varied, 150s × 600 shows, 30h | 320,352–401,707 | 58,977–78,123 | 1,077–1,201 | 311,069 ₽; 8 items | 18,185–62,490 ₽ |
| Varied, 600s × 150 shows, 30h | 615,909–723,299 | 83,265–120,356 | 2,643–3,073 | 638,569 ₽; 9 items | 164,112–276,201 ₽ |
| Conversation, 600s × 150, 30h | 1,352,241–1,526,219 | 151,699–240,566 | 4,772–5,560 | 1,138,469 ₽; 10 items | 288,591–496,219 ₽ |
| Quiet sound throughout, 30h | 77–85 | 7–9 | 0 | 0 ₽ | 56–65 ₽ |
| Consistent clipping, 30h | 34–38 | 6 | 0 | 0 ₽ | 30–73 ₽ |
| Entirely idle, 30h | 0 | 4–5 | 0 | 0 ₽ | 1,850 ₽ original money; no gross revenue |
| Varied, 600s × 250, 50h | 3,657,214–4,334,132 | 469,675–607,584 | 16,727–19,436 | 3,188,369 ₽; all 11 equipment products | 3,015,560–4,106,360 ₽ |

The 50-hour group paid 31,620 ₽ for food. Across 30-hour mixed/active model sessions, food cost 18,870–24,905 ₽. Donations and subscription gross are recorded separately and subjected to the actual game fee/transfer rules. Example seed 13 at 50h: donation gross 4,420,690 ₽; membership gross 4,069,339 ₽; platform fee 1,018,802 ₽; bank-style in-game transfer fees 146,728 ₽; equipment 3,188,369 ₽; food 31,620 ₽; balance 4,106,360 ₽ including original 1,850 ₽. No fake payment from merely observing a viewer. Earlier mixed-style results include some declining episodes; these are not required thresholds. The scripted conversation policy often grows faster than the mixed one (it never intentionally clips); actual gameplay need not follow either line.

## Explicit low-money recovery

In the existing directed case, 21 ordinary food purchases and consumption use starting resources, then 1,800 game minutes drain the host. Balance is 65 ₽, fridge empty, energy 0, hunger 100%. Sleep restores energy without charging. After 27 ordinary 150-second active broadcasts with adequate mic gain, actual pending proceeds permit withdrawal and an ordinary 85 ₽ food purchase. No loan, generated reward, forced death/exit or cash injection. Severe stress affects engagement but not the actual equipment or arena outcome. It is intentionally a harsh case: continuing to neglect sound/food can remain difficult. Food advice now exposes the actual shortage and fee-aware potential transfer without changing the state. A full game-time free rest is not free food and no new recovery rewards were added.

## Long-tail, confirmed schema-v5 limitation (found by the earlier catalogue audit)

A valid *synthetic* v5 boundary profile: start from a valid new profile, explicitly set `TotalGrossDonations=PendingDonations=999999999`, and `AnonymousFollowers=LifetimeFollows=5000000`, reputation 85. Store in an isolated test path. Using free studio seed 4813, mic .55, active simulated rounds/chat for 600 real seconds, `Freeze()` produced **85,337 ₽** payable. `FinishStream()` returned false, `WithdrawDonations()` returned false, and `HasPendingSettlement` remained true. This is not observed at the above natural 30–50 hour path; it proves that the numeric 1-billion cap can deadlock a hypothetical very late non-withdrawing career. The wallet can also block a whole withdrawal when the destination would exceed its cap.

The separate v6 source-only implementation is described in [WIDE_CAREER_WALLET.md](WIDE_CAREER_WALLET.md); that work is not part of this historical catalogue test or released 0.1.2. The original fix criteria were: choose an internally consistent wide pending/wallet/fee/receipt schema or an equivalent fully reconciled overflow-account solution; support intentional fee-aware partial withdrawal; preserve old v1–v5 values/old price receipts exactly; keep all purchase, entertainment, membership, contract, diary and UI values in the same authoritative arithmetic without silent clamping, dropped payouts, double withdrawal or duplicate settlement. Run old-tag migration, 1B +/-1, 2B and 2^31 boundary, long cumulative ledger/fee arithmetic, save/retry on lock, replay/corruption, local UI large-number formatting, release rollback and native test before broadcasting to users. See the implementation note for its actual status and qualification requirements.
