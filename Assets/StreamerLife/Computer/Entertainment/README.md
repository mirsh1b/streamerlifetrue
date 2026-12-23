# Игротека: локальные игровые развлечения
This module owns only presentation of the fictional offline entertainment inside the streamer game. It does not open real casino sites, take deposits or process withdrawals, connect accounts, implement a skins market, or access money outside the existing career ₽ wallet.

EntertainmentApp requires a concrete IEntertainmentData implementation. It cannot produce chance outcomes or mutate a wallet by itself. A future adapter must bind the actual immutable game catalog, profile ledger, owned cosmetic collection and successful atomic CareerService receipts. No fake provider is registered.

UI controls:
* 3 games, separate owned collection and paginated persisted journal.
* Quotes, exact game odds and a full scrollable rules page. The price/choice is checked again immediately before commit. No automatic repeat, metered real purchase or simulated near-miss animation.
* All results use the saved receipt. Wheel/reel artwork receives the committed integer result; an item card receives its actual tier. No cosmetic item is represented as redeemable real money. Selected options or unaffordable confirmations cannot execute.
* Monochrome original vector art, keyboard focus order and reduced-motion choices follow the existing computer app.

Source is compiled against official UnityEngine/UGUI references. This is not a recorded Unity player session; the complete feature requires the real domain and registered desktop integration, followed by licensed native and human UX verification.
