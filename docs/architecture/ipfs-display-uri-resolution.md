# IPFS display URI resolution

## Decision

Resolve business-object data-item addresses at display time through a small, replaceable UI strategy. The AccountApp owns the selected IPFS gateway setting and supplies the strategy to the reusable component tree. Persisted ledger payloads remain unchanged.

## Responsibility inventory

| Responsibility | Current owner | Target owner |
|---|---|---|
| Persist a data item's storage kind, CID, and original URI | `BusinessObjectDataItem` | unchanged |
| Select the URI used by previews and actions | individual Razor components | `IBusinessObjectDataItemUriResolver` |
| Convert an IPFS CID to a display URI | ad hoc stored URI/fallback logic | `IpfsGatewayDataItemUriResolver` for path gateways or `IpfsContentEndpointDataItemUriResolver` when the endpoint needs the original filename to return the correct MIME type |
| Select the local or remote gateway | upload-time AccountApp configuration only | AccountApp composition root and `AccountApp:IpfsGatewayBaseUri`; local Light-mode demos can additionally select `AccountApp:IpfsContentEndpointUri` for filename-aware MIME responses |
| Make the strategy available to nested reusable components | none | AccountApp root cascading value |

This is a local provider-isolation change in the existing UI project. It does not justify a new project: the contract has one UI-projection method, introduces no SDK or transport dependency, and follows the existing `Components -> BusinessObjects` reference direction.

## Pattern selection record

### Forces

- The gateway must be replaceable between local and remote deployments.
- Components must not read AccountApp configuration or hard-code a public gateway.
- IPFS display addresses must ignore stale persisted host URLs and use the current gateway.
- URL and inline data items must retain their existing URI behavior.
- Tests must exercise address selection without a browser, node, or network.

### Selected pattern

Strategy: `IBusinessObjectDataItemUriResolver` is the stable UI contract. `IpfsGatewayDataItemUriResolver` supports ordinary path gateways, while `IpfsContentEndpointDataItemUriResolver` sends the CID and original filename to a content endpoint so SVG, PDF, audio, and video responses keep their MIME type. A small component base consumes the optional cascaded strategy and preserves stored-URI fallback for component hosts that have not opted in.

`IpfsContentEndpointDataItemUriResolver` is intended for the local node-control Light-mode endpoint. Pro/remote deployments must use a dedicated anonymous, read-only content endpoint (preferably on a content-only origin) or retain the ordinary path-gateway resolver; browser media elements cannot attach an admin API key.

### Rejected alternatives

- Mutating or migrating stored ledger payloads: binds immutable content to one deployment and does not support later switching.
- Static global gateway state: introduces hidden process-wide state and makes parallel tests and multi-app hosting unsafe.
- Reading configuration in each component: couples the reusable component project to AccountApp and scatters raw keys.
- A factory or provider catalog: unnecessary for one selected display strategy; DI already owns implementation selection.
- Extending the storage driver: display URI selection performs no I/O and should not acquire upload/read dependencies.

## Dependency direction

```text
AccountApp composition/configuration
  -> Components display strategy
  -> BusinessObjects data-item model and URI helper
```

No new project reference or partial class is introduced. Core and BusinessObjects remain independent from AccountApp and Razor components.

## Testability and acceptance gates

- An isolated unit test proves an IPFS item with a stale stored URL resolves through the configured gateway.
- A negative unit test proves ordinary URL items are not rewritten.
- A component smoke test proves a cascaded resolver changes rendered media links.
- AccountApp composition resolves and cascades the configured strategy.
- Production component code no longer dereferences `BusinessObjectDataItem.Uri` directly for preview/open/download behavior.
- Existing component hosts without a cascaded strategy continue using the stored URI.
