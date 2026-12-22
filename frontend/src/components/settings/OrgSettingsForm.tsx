"use client";

import { useEffect, useState } from "react";
import { ApiProblemError, errorMessage, type ProblemDetails } from "@/lib/api/problem";
import { fieldError } from "@/lib/auth/client";
import { formatMoney, safeAccent } from "@/lib/money";
import { loadOrgSettings, saveOrgSettings, type OrgSettings } from "@/lib/org/client";
import { ProblemAlert } from "@/components/auth/ProblemAlert";
import { useWorkspace } from "@/components/shell/workspace";

type FormState = {
  name: string;
  address: string;
  taxId: string;
  accentColorHex: string;
  currencyCode: string;
  taxLabel: string;
  taxPercent: string;
  receiptHeader: string;
  receiptFooter: string;
  lowStockDefaultThreshold: string;
  expiryWarnWithinDays: string;
  loyaltyEnabled: boolean;
  loyaltyPointsPerCurrencyUnit: string;
  loyaltyCurrencyPerPoint: string;
  allowCashierSameDayVoid: boolean;
  isDemo: boolean;
};

function toForm(settings: OrgSettings): FormState {
  return {
    name: settings.name,
    address: settings.address ?? "",
    taxId: settings.taxId ?? "",
    accentColorHex: settings.accentColorHex,
    currencyCode: settings.currencyCode,
    taxLabel: settings.taxLabel,
    taxPercent: String(settings.taxPercent),
    receiptHeader: settings.receiptHeader ?? "",
    receiptFooter: settings.receiptFooter ?? "",
    lowStockDefaultThreshold: String(settings.lowStockDefaultThreshold),
    expiryWarnWithinDays: String(settings.expiryWarnWithinDays),
    loyaltyEnabled: settings.loyaltyEnabled,
    loyaltyPointsPerCurrencyUnit: String(settings.loyaltyPointsPerCurrencyUnit),
    loyaltyCurrencyPerPoint: String(settings.loyaltyCurrencyPerPoint),
    allowCashierSameDayVoid: settings.allowCashierSameDayVoid,
    isDemo: settings.isDemo,
  };
}

function Field({
  id,
  label,
  error,
  children,
}: {
  id: string;
  label: string;
  error?: string;
  children: React.ReactNode;
}) {
  return (
    <div>
      <label htmlFor={id} className="mb-1 block text-sm font-medium">
        {label}
      </label>
      {children}
      {error ? <p className="mt-1 text-sm text-danger">{error}</p> : null}
    </div>
  );
}

const controlClass = "h-11 w-full border border-line bg-panel px-3 text-base text-ink outline-none";

export function OrgSettingsForm() {
  const { session, setAccent } = useWorkspace();
  const canEdit = session.role === "Owner";
  const [form, setForm] = useState<FormState | null>(null);
  const [problem, setProblem] = useState<ProblemDetails | null>(null);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [saved, setSaved] = useState(false);
  const [pending, setPending] = useState(false);

  useEffect(() => {
    let cancelled = false;
    loadOrgSettings()
      .then((settings) => {
        if (cancelled) return;
        setForm(toForm(settings));
        setAccent(safeAccent(settings.accentColorHex));
      })
      .catch((caught: unknown) => {
        if (!cancelled) setLoadError(errorMessage(caught));
      });
    return () => {
      cancelled = true;
    };
  }, [setAccent]);

  function update<K extends keyof FormState>(key: K, value: FormState[K]) {
    setForm((current) => (current ? { ...current, [key]: value } : current));
    setSaved(false);
  }

  async function onSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!form || !canEdit) return;

    const taxPercent = Number(form.taxPercent);
    const lowStock = Number(form.lowStockDefaultThreshold);
    const expiryDays = Number(form.expiryWarnWithinDays);
    const earnRate = Number(form.loyaltyPointsPerCurrencyUnit);
    const redeemRate = Number(form.loyaltyCurrencyPerPoint);
    if (!/^#[0-9A-Fa-f]{6}$/.test(form.accentColorHex)) {
      setProblem({
        title: "Check the accent color",
        status: 400,
        detail: "Accent color must be in #RRGGBB format.",
        code: "validation_error",
      });
      return;
    }
    if (form.taxPercent.trim() === "" || !Number.isFinite(taxPercent) || taxPercent < 0 || taxPercent > 100) {
      setProblem({
        title: "Check the tax rate",
        status: 400,
        detail: "Tax percent must be between 0 and 100.",
        code: "validation_error",
      });
      return;
    }
    if (
      form.lowStockDefaultThreshold.trim() === "" ||
      !Number.isInteger(lowStock) ||
      lowStock < 0 ||
      form.expiryWarnWithinDays.trim() === "" ||
      !Number.isInteger(expiryDays) ||
      expiryDays < 0
    ) {
      setProblem({
        title: "Check the stock rules",
        status: 400,
        detail: "Low stock and expiry warning must be whole numbers, zero or greater.",
        code: "validation_error",
      });
      return;
    }
    if (
      form.loyaltyPointsPerCurrencyUnit.trim() === "" ||
      !Number.isFinite(earnRate) ||
      earnRate <= 0 ||
      form.loyaltyCurrencyPerPoint.trim() === "" ||
      !Number.isFinite(redeemRate) ||
      redeemRate <= 0
    ) {
      setProblem({
        title: "Check loyalty rates",
        status: 400,
        detail: "Loyalty earn and redeem rates must be numbers greater than zero.",
        code: "validation_error",
      });
      return;
    }

    setPending(true);
    setProblem(null);
    try {
      const savedSettings = await saveOrgSettings({
        name: form.name.trim(),
        address: form.address,
        taxId: form.taxId,
        accentColorHex: form.accentColorHex,
        currencyCode: form.currencyCode.trim().toUpperCase(),
        taxLabel: form.taxLabel.trim(),
        taxPercent,
        receiptHeader: form.receiptHeader,
        receiptFooter: form.receiptFooter,
        lowStockDefaultThreshold: lowStock,
        expiryWarnWithinDays: expiryDays,
        loyaltyEnabled: form.loyaltyEnabled,
        loyaltyPointsPerCurrencyUnit: earnRate,
        loyaltyCurrencyPerPoint: redeemRate,
        allowCashierSameDayVoid: form.allowCashierSameDayVoid,
      });
      setForm(toForm(savedSettings));
      setAccent(safeAccent(savedSettings.accentColorHex));
      setSaved(true);
    } catch (caught) {
      setProblem(
        caught instanceof ApiProblemError
          ? caught.problem
          : { title: "Request failed", status: 0, detail: errorMessage(caught) },
      );
    } finally {
      setPending(false);
    }
  }

  if (loadError) {
    return <p className="text-sm text-danger">{loadError}</p>;
  }
  if (!form) {
    return <p className="text-sm text-muted">Loading organization settings…</p>;
  }

  const accent = safeAccent(form.accentColorHex);
  const currency = form.currencyCode.trim().toUpperCase() || "PHP";

  return (
    <form className="grid gap-6 lg:grid-cols-[minmax(0,1fr)_280px]" onSubmit={onSubmit}>
      <div className="flex flex-col gap-4 border border-line bg-panel p-4">
        <div>
          <h1 className="text-2xl font-semibold tracking-tight">Organization settings</h1>
          <p className="mt-2 text-sm leading-6 text-muted">
            {canEdit
              ? "Owners can change how the shop appears on receipts. New shops start in PHP."
              : "Only the Owner can change organization settings. You can still review them."}
          </p>
          {form.isDemo ? <p className="mt-2 text-sm font-medium">This is a demo shop.</p> : null}
        </div>
        <ProblemAlert problem={problem} />
        <Field id="name" label="Shop name" error={fieldError(problem, "name")}>
          <input
            id="name"
            className={controlClass}
            required
            maxLength={200}
            disabled={!canEdit}
            value={form.name}
            onChange={(event) => update("name", event.target.value)}
          />
        </Field>
        <Field id="address" label="Address" error={fieldError(problem, "address")}>
          <textarea
            id="address"
            className="min-h-20 w-full border border-line bg-panel px-3 py-2 text-base"
            maxLength={500}
            disabled={!canEdit}
            value={form.address}
            onChange={(event) => update("address", event.target.value)}
          />
        </Field>
        <Field id="taxId" label="Tax ID" error={fieldError(problem, "taxId")}>
          <input
            id="taxId"
            className={controlClass}
            maxLength={50}
            disabled={!canEdit}
            value={form.taxId}
            onChange={(event) => update("taxId", event.target.value)}
          />
        </Field>
        <div className="grid gap-4 sm:grid-cols-3">
          <Field id="currencyCode" label="Currency" error={fieldError(problem, "currencyCode")}>
            <input
              id="currencyCode"
              className={controlClass}
              maxLength={3}
              disabled={!canEdit}
              value={form.currencyCode}
              onChange={(event) => update("currencyCode", event.target.value.toUpperCase())}
            />
          </Field>
          <Field id="taxLabel" label="Tax label" error={fieldError(problem, "taxLabel")}>
            <input
              id="taxLabel"
              className={controlClass}
              maxLength={20}
              disabled={!canEdit}
              value={form.taxLabel}
              onChange={(event) => update("taxLabel", event.target.value)}
            />
          </Field>
          <Field id="taxPercent" label="Tax percent" error={fieldError(problem, "taxPercent")}>
            <input
              id="taxPercent"
              className={controlClass}
              inputMode="decimal"
              disabled={!canEdit}
              value={form.taxPercent}
              onChange={(event) => update("taxPercent", event.target.value)}
            />
          </Field>
        </div>
        <Field id="accentColorHex" label="Accent color" error={fieldError(problem, "accentColorHex")}>
          <div className="flex gap-2">
            <input
              id="accentColorHex"
              type="color"
              className="h-11 w-14 border border-line bg-panel p-1"
              disabled={!canEdit}
              value={accent}
              onChange={(event) => update("accentColorHex", event.target.value.toUpperCase())}
            />
            <input
              aria-label="Accent hex"
              className={`${controlClass} font-mono`}
              maxLength={7}
              disabled={!canEdit}
              value={form.accentColorHex}
              onChange={(event) => update("accentColorHex", event.target.value)}
            />
          </div>
        </Field>
        <Field id="receiptHeader" label="Receipt header" error={fieldError(problem, "receiptHeader")}>
          <textarea
            id="receiptHeader"
            className="min-h-16 w-full border border-line bg-panel px-3 py-2 text-base"
            maxLength={500}
            disabled={!canEdit}
            value={form.receiptHeader}
            onChange={(event) => update("receiptHeader", event.target.value)}
          />
        </Field>
        <Field id="receiptFooter" label="Receipt footer" error={fieldError(problem, "receiptFooter")}>
          <textarea
            id="receiptFooter"
            className="min-h-16 w-full border border-line bg-panel px-3 py-2 text-base"
            maxLength={500}
            disabled={!canEdit}
            value={form.receiptFooter}
            onChange={(event) => update("receiptFooter", event.target.value)}
          />
        </Field>
        <div className="grid gap-4 sm:grid-cols-2">
          <Field
            id="lowStockDefaultThreshold"
            label="Low stock threshold"
            error={fieldError(problem, "lowStockDefaultThreshold")}
          >
            <input
              id="lowStockDefaultThreshold"
              className={controlClass}
              inputMode="numeric"
              disabled={!canEdit}
              value={form.lowStockDefaultThreshold}
              onChange={(event) => update("lowStockDefaultThreshold", event.target.value)}
            />
          </Field>
          <Field
            id="expiryWarnWithinDays"
            label="Expiry warning (days)"
            error={fieldError(problem, "expiryWarnWithinDays")}
          >
            <input
              id="expiryWarnWithinDays"
              className={controlClass}
              inputMode="numeric"
              disabled={!canEdit}
              value={form.expiryWarnWithinDays}
              onChange={(event) => update("expiryWarnWithinDays", event.target.value)}
            />
          </Field>
        </div>
        <label className="flex items-start gap-3 text-sm">
          <input
            type="checkbox"
            className="mt-1 h-4 w-4"
            disabled={!canEdit}
            checked={form.loyaltyEnabled}
            onChange={(event) => update("loyaltyEnabled", event.target.checked)}
          />
          <span>Loyalty is enabled for this shop</span>
        </label>
        <div className="grid gap-4 sm:grid-cols-2">
          <Field
            id="loyaltyPointsPerCurrencyUnit"
            label="Points earned per currency unit"
            error={fieldError(problem, "loyaltyPointsPerCurrencyUnit")}
          >
            <input
              id="loyaltyPointsPerCurrencyUnit"
              className={controlClass}
              inputMode="decimal"
              disabled={!canEdit}
              value={form.loyaltyPointsPerCurrencyUnit}
              onChange={(event) => update("loyaltyPointsPerCurrencyUnit", event.target.value)}
            />
          </Field>
          <Field
            id="loyaltyCurrencyPerPoint"
            label="Currency value per redeemed point"
            error={fieldError(problem, "loyaltyCurrencyPerPoint")}
          >
            <input
              id="loyaltyCurrencyPerPoint"
              className={controlClass}
              inputMode="decimal"
              disabled={!canEdit}
              value={form.loyaltyCurrencyPerPoint}
              onChange={(event) => update("loyaltyCurrencyPerPoint", event.target.value)}
            />
          </Field>
        </div>
        <label className="flex items-start gap-3 text-sm">
          <input
            type="checkbox"
            className="mt-1 h-4 w-4"
            disabled={!canEdit}
            checked={form.allowCashierSameDayVoid}
            onChange={(event) => update("allowCashierSameDayVoid", event.target.checked)}
          />
          <span>Cashiers may void a sale on the same day</span>
        </label>
        {canEdit ? (
          <div className="flex items-center gap-3">
            <button
              type="submit"
              disabled={pending}
              className="h-11 bg-stall px-4 text-sm font-medium text-stall-ink disabled:opacity-60"
            >
              {pending ? "Saving…" : "Save settings"}
            </button>
            {saved ? <p className="text-sm text-muted">Saved.</p> : null}
          </div>
        ) : null}
      </div>
      <aside className="h-fit border border-line bg-paper p-4" style={{ borderTop: `4px solid ${accent}` }}>
        <p className="text-xs font-medium uppercase tracking-[0.14em] text-muted">Receipt preview</p>
        <p className="mt-3 text-lg font-semibold">{form.name || "Shop name"}</p>
        {form.address ? <p className="mt-1 text-sm text-muted">{form.address}</p> : null}
        {form.receiptHeader ? <p className="mt-3 text-sm">{form.receiptHeader}</p> : null}
        <div className="mt-4 flex items-baseline justify-between gap-3 border-t border-line pt-3 text-sm">
          <span>Sample item</span>
          <span className="font-mono text-money">{formatMoney(128, currency)}</span>
        </div>
        <p className="mt-2 text-xs text-muted">
          {form.taxLabel || "VAT"} {form.taxPercent || "0"}%
        </p>
        {form.receiptFooter ? <p className="mt-3 text-sm">{form.receiptFooter}</p> : null}
        <p className="mt-4 font-mono text-xs text-muted">{form.accentColorHex}</p>
      </aside>
    </form>
  );
}
