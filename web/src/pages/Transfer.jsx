/* eslint-disable react-hooks/set-state-in-effect */
import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { Focus, Shell } from "../components/Shell.jsx";
import { api, qs } from "../api.js";
import { Alert, Button, Card, Field, Input, Row, cx, initials, maskWallet, rupiah, ui, useAsync } from "../utils.jsx";

export default function Transfer() {
    const wallet = useAsync(() => api("/api/v1/wallets/me"), []);

    const [query, setQuery] = useState("");
    const [recipient, setRecipient] = useState(null);
    const [lookupMsg, setLookupMsg] = useState("");
    const [amountText, setAmountText] = useState("");
    const [note, setNote] = useState("");
    const [step, setStep] = useState("form");
    const [result, setResult] = useState(null);
    const [error, setError] = useState("");
    const [busy, setBusy] = useState(false);

    const amount = Number(amountText.replace(/\D/g, ""));
    const balance = wallet.data?.balance ?? 0;

    useEffect(() => {
        setRecipient(null);
        setLookupMsg("");
        if (query.trim().length < 3) return;
        let alive = true;
        const timer = setTimeout(() => {
        api("/api/v1/wallets/recipient" + qs({ query: query.trim() }))
            .then((r) => alive && setRecipient(r))
            .catch((err) => alive && setLookupMsg(err.status === 404 ? "Penerima tidak ditemukan." : err.message));
        }, 500);
        return () => {
            alive = false;
            clearTimeout(timer);
        };
    }, [query]);

    function review() {
        setError("");
        if (!recipient) return setError("Pilih penerima yang valid terlebih dahulu.");
        if (recipient.walletNumber === wallet.data?.walletNumber) return setError("Tidak bisa transfer ke dompet sendiri.");
        if (!amount) return setError("Masukkan nominal transfer.");
        if (amount > balance) return setError("Saldo tidak mencukupi.");
        setStep("confirm");
    }

    async function send() {
        setBusy(true);
        setError("");
        try {
            setResult(await api("/api/v1/transfers", {
                method: "POST",
                body: { receiverWalletNumber: recipient.walletNumber, amount, description: note.trim() || undefined },
            }));
            setStep("success");
        } catch (err) {
            setError(err.message);
        } finally {
            setBusy(false);
        }
    }

    if (step === "confirm") {
        return (
        <Focus onBack={() => setStep("form")} backLabel="Kembali ke transfer">
            <h2 className="text-xl font-bold">Konfirmasi transfer</h2>
            <p className="text-muted">Periksa kembali detail sebelum mengirim.</p>
            <Alert>{error}</Alert>
            <Row label="Penerima">{recipient.ownerName}</Row>
            <Row label="Nominal">{rupiah(amount)}</Row>
            <Row label="Catatan">{note || "-"}</Row>
            <Row label="Sisa saldo setelah transfer" total>{rupiah(balance - amount)}</Row>
            <Button onClick={send} disabled={busy}>{busy ? "Memproses..." : "Konfirmasi transfer"}</Button>
        </Focus>
        );
    }

    if (step === "success") {
        return (
        <Focus>
            <div className="mx-auto mb-2.5 grid size-18 place-items-center rounded-full bg-soft text-4xl text-brand">✓</div>
            <h2 className="text-center text-xl font-bold">Transfer berhasil</h2>
            <p className="text-center text-muted">{rupiah(result.amount)} berhasil dikirim ke {result.receiverName}.</p>
            <p className="text-center text-xs text-muted">No. referensi {result.referenceNo}</p>
            <Link className={cx(ui.btn, ui.primary)} to="/aktivitas">Lihat riwayat transaksi</Link>
            <p className="text-center"><Link className={ui.link} to="/beranda">Kembali ke beranda</Link></p>
        </Focus>
        );
    }

    return (
        <Shell eyebrow="TRANSAKSI" title="Transfer saldo" subtitle="Kirim saldo dengan aman ke pengguna KodaWallet lain.">
        <div className={ui.gridMain}>
            <Card flush>
            <h3 className="text-lg font-bold">Detail transfer</h3>
            <Alert>{error}</Alert>
            <Field label="Cari username / nomor dompet">
                <Input value={query} onChange={(e) => setQuery(e.target.value)} placeholder="bima" />
            </Field>
            {lookupMsg && <p className="text-xs text-danger">{lookupMsg}</p>}
            {recipient && (
                <div className="my-2.5 flex items-center gap-3 rounded-xl bg-soft p-3.5">
                <span className="grid size-11 place-items-center rounded-full bg-brand font-bold text-white">{initials(recipient.ownerName)}</span>
                <div><b>{recipient.ownerName}</b><br /><small className="text-muted">@{recipient.userName} · {maskWallet(recipient.walletNumber)}</small></div>
                <span className="ml-auto font-bold text-brand">✓</span>
                </div>
            )}
            <Field label="Nominal transfer">
                <Input inputMode="numeric" placeholder="Rp 75.000" value={amount ? rupiah(amount) : ""} onChange={(e) => setAmountText(e.target.value)} />
            </Field>
            <Field label="Catatan (opsional)">
                <Input value={note} maxLength={200} onChange={(e) => setNote(e.target.value)} placeholder="Bayar makan siang" />
            </Field>
            <Button onClick={review}>Tinjau transfer</Button>
            </Card>
            <Card flush>
            <h3 className="text-lg font-bold">Dompet saya</h3>
            <p className="text-muted">Saldo tersedia</p>
            <div className={ui.balanceSm}>{rupiah(balance)}</div>
            <p className="text-xs text-muted">Pastikan penerima dan nominal sudah benar sebelum melanjutkan.</p>
            </Card>
        </div>
        </Shell>
    );
}
