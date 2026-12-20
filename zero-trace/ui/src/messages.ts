// Из inventory.v1.schema.json, обновляется node generate.mjs
export type AppSummary = { id: string; name: string; publisher: string | null; version: string | null; installDate: string | null; estimatedBytes: string | null; sizeSource: "Registry" | "Unknown"; installLocation: string | null; source: "Registry"; scope: "HKCU" | "HKLM"; registryView: "32" | "64"; kind: string; flags: { protected: boolean; system: boolean; update: boolean; msiVerified: boolean }; warnings: Array<string> }
export type Message =
  | { v: 1; type: "inventory.start"; requestId: string }
  | { v: 1; type: "inventory.cancel"; requestId: string; jobId: string }
  | { v: 1; type: "accepted"; requestId: string; jobId: string }
  | { v: 1; type: "rejected"; requestId: string; code: string }
  | { v: 1; type: "hello" }
  | { v: 1; type: "scan"; jobId: string }
  | { v: 1; type: "cancel"; jobId: string }
  | { v: 1; type: "progress"; jobId: string; seq: number; payload: { stage: string; done: number; total: number | null } }
  | { v: 1; type: "items"; jobId: string; seq: number; payload: { entries: Array<AppSummary> } }
  | { v: 1; type: "warning"; jobId: string; seq: number; payload: { code: string; source: string } }
  | { v: 1; type: "finished"; jobId: string; seq: number; payload: { status: "Succeeded" | "Partial" | "Failed" | "Cancelled"; count: number; coverage: Array<string>; error: string | null } }
