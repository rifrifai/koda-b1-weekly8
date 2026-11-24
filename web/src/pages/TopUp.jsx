/* eslint-disable react-hooks/set-state-in-effect */
import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { Focus, Shell } from "../components/Shell.jsx";
import { api } from "../api.js";
import { Alert, Badge, Button, Card, FakeQr, Field, Input, Row, Spinner, cx, rupiah, ui, useAsync } from "../utils.jsx";

export default function TopUp() {
    const wallet = useAsync(() => api("/api/v1/wallets/me"), []);
    const methods = useAsync(() => api("/api/v1/payment-methods"), []);

    const [amountText, setAmountText] = useState("");
    const [methodCode, setMethodCode] = useState("");
    const [step, setStep] = useState("form"); 
    const [request, setRequest] = useState(null); 
    const [result, setResult] = useState(null); 
    const [error, setError] = useState("");
    const [busy, setBusy] = useState(false);

    const amount = Number(amountText.replace(/\D/g, ""));
    const method = methods.data?.find((m) => m.code === methodCode);
    const balance = wallet.data?.balance ?? 0;

    useEffect(() => {
        if (methods.data?.length && !methodCode) setMethodCode(methods.data[0].code);
    }, [methods.data, methodCode]);

    async function next() {
        if (!amount) return setError("Masukkan nominal isi saldo.");
        if (!method) return setError("Pilih metode pembayaran.");
        setBusy(true);
        setError("");
        try {
            const res = await api("/api/v1/wallets/me/topups", {
                method: "POST",
                body: { amount, paymentMethodCode: method.code, description: `Top up melalui ${method.name}` },
            });
            setRequest(res);
            setStep(method.code === "QRIS" ? "qris" : "confirm");
        } catch (err) {
            setError(err.message);
        } finally {
            setBusy(false);
        }
    }

    async function simulate() {
        setBusy(true);
        setError("");
        try {
            setResult(await api(`/api/v1/topups/${request.topUpRequestId}/confirm`, { method: "POST" }));
            setStep("success");
        } catch (err) {
            setError(err.message);
        } finally {
            setBusy(false);
        }
    }

    const summary = (
        <>
        <Row label="Nominal isi saldo">{rupiah(amount)}</Row>
        <Row label="Metode pembayaran">{method?.name}</Row>
        <Row label="Saldo setelah pembayaran" total>{rupiah(balance + amount)}</Row>
        </>
    );

    if (step === "confirm") {
        return (
        <Focus onBack={() => setStep("form")} backLabel="Kembali ke isi saldo">
            <h2 className="text-xl font-bold">Konfirmasi isi saldo</h2>
            <p className="text-muted">Periksa detail sebelum simulasi pembayaran.</p>
            <Alert>{error}</Alert>
            <Row label="Dompet tujuan">{wallet.data?.ownerName}</Row>
            {summary}
            <Button onClick={simulate} disabled={busy}>{busy ? "Memproses..." : "Simulasikan pembayaran"}</Button>
        </Focus>
        );
    }

    if (step === "qris") {
        return (
        <Focus onBack={() => setStep("form")} backLabel="Ubah metode pembayaran">
            <h2 className="text-xl font-bold">Pembayaran QRIS</h2>
            <p className="text-muted">Pindai kode QR melalui aplikasi pembayaranmu.</p>
            <Alert>{error}</Alert>
            <div className="mx-auto mt-3 mb-1 w-44 rounded-lg border border-line bg-white p-2"><FakeQr seed={request.providerReference} /></div>
            <p className="text-center text-xs text-muted">Kode demo, bukan untuk pembayaran nyata.</p>
            {summary}
            <Button onClick={simulate} disabled={busy}>{busy ? "Memproses..." : "Simulasikan pembayaran QRIS"}</Button>
        </Focus>
        );
    }

    if (step === "success") {
        return (
        <Focus>
            <div className="mx-auto mb-2.5 grid size-18 place-items-center rounded-full bg-soft text-4xl text-brand">✓</div>
            <h2 className="text-center text-xl font-bold">Isi saldo berhasil</h2>
            <p className="text-center text-muted">{rupiah(result.amount)} telah ditambahkan ke dompetmu.</p>
            <p className="text-center text-xs text-muted">No. referensi {result.referenceNo}<br />Saldo sekarang {rupiah(result.balanceAfter)}</p>
            <Link className={cx(ui.btn, ui.primary)} to="/aktivitas">Lihat riwayat transaksi</Link>
            <p className="text-center"><Link className={ui.link} to="/beranda">Kembali ke beranda</Link></p>
        </Focus>
        );
    }

    return (
        <Shell eyebrow="TRANSAKSI" title="Isi saldo" subtitle="Pilih nominal dan metode pembayaran yang tersedia.">
        <div className={ui.gridMain}>
            <Card flush>
                <h3 className="text-lg font-bold">Buat permintaan isi saldo</h3>
                <p className="text-muted">Saldo baru bertambah setelah pembayaran dikonfirmasi.</p>
                <Alert>{error || methods.error}</Alert>
                <Field label="Nominal isi saldo">
                    <Input inputMode="numeric" placeholder="Rp 250.000" value={amount ? rupiah(amount) : ""} onChange={(e) => setAmountText(e.target.value)} />
                </Field>
                <p className="mt-3.5 mb-1.5 text-xs font-semibold text-muted">Metode pembayaran</p>
                {methods.loading ? <Spinner /> : (
                    <div className="grid gap-x-4 sm:grid-cols-2">
                    {methods.data?.map((m) => (
                        <button type="button" key={m.id} onClick={() => setMethodCode(m.code)}
                        className={cx("mb-3.5 flex cursor-pointer flex-col gap-1 rounded-xl border bg-soft p-4 text-left",
                            m.code === methodCode ? "border-2 border-brand" : "border-line")}>
                        <b>{m.name}</b>
                        <small className="text-muted">{m.code === methodCode ? "Metode terpilih · simulasi" : "Pembayaran simulasi"}</small>
                        </button>
                    ))}
                    </div>
                )}
                <Button onClick={next} disabled={busy}>{busy ? "Memproses..." : "Lanjutkan pembayaran"}</Button>
            </Card>
            <Card flush>
                <h3 className="text-lg font-bold">Ringkasan akun</h3>
                <p className="text-muted">Saldo saat ini</p>
                <div className={ui.balanceSm}>{rupiah(balance)}</div>
                <div className="flex items-center justify-between border-t border-line pt-3">
                    <span className="text-muted">Status dompet</span>{wallet.data && <Badge status={wallet.data.status} />}
            </div>
            </Card>
        </div>
        </Shell>
    );
}
