# Игротека: локальные игровые развлечения
This module owns only presentation of the fictional offline entertainment inside the streamer game. It does not open real casino sites, take deposits or process withdrawals, connect accounts, implement a skins market, or access money outside the existing career ₽ wallet.

EntertainmentApp requires a concrete IEntertainmentData implementation. CareerEntertainmentAdapter directly binds the actual immutable EntertainmentCatalog, profile ledger, owned cosmetic collection and successful atomic CareerService receipts using the exact expected transaction id. Both the local app and virtual_entertainment live format register this same adapter and controller; only the layout differs. The live host preserves common real audience, chat, mic, pause and stream settlement. No fake provider exists.

UI controls:
* Three actual games; 43 selectable roulette outcomes/conditions, six allowed game amounts, five slot symbols, eight unique original collectible badge illustrations, separate owned collection and paginated latest persisted journal.
* Quotes, exact game odds and a full scrollable rules page. The price/choice is checked again immediately before commit. No automatic repeat, metered real purchase or simulated near-miss animation.
* All results use the saved receipt. Wheel/reel artwork receives the committed integer result; an item card receives its actual tier. No cosmetic item is represented as redeemable real money. Selected options or unaffordable confirmations cannot execute.
* Monochrome original vector art, keyboard focus order and reduced-motion choices follow the existing computer app.

The direct game-odds digest enumerates only the authoritative public payout/weight methods and displays their exact results. It does not roll outcomes. The full catalog rules remain available on a scrolling page. All text is original Russian UI; the vectors are original geometric art with no third-party image dependencies.

Run the pure adapter proof from the project root (disposable generated save only):
dotnet run --project Assets/StreamerLife/Computer/Entertainment/Validation~/AdapterProof.csproj -c Release
This verifies actual quoted terms, wallet, receipt idempotence, save reload, cosmetic mapping, stream format and receipt-linked diary events. Source is also compiled against official UnityEngine/UGUI/HDRP references. It is not a recorded Unity player session. The opt-in PC development probe invokes actual buttons in a separate disposable profile, verifies cancel/no debit, real receipt/collection/ledger and returning to studio; native/human UX evidence remains separate.

Refresh is keyed by the authoritative career profile identity and revision, selected quote, current session identity and settlement/load availability. The exact-domain adapter proof measured 0 managed bytes allocated in 5,000 unchanged offline reads and 0 in 5,000 unchanged live reads; actual elapsed-second change updates only the stats line, keeping the same saved ledger arrays. This is a measured managed code path, not a graphics/FPS or player hardware benchmark.
