import { useState } from "react";
import { useNavigate, useSearchParams } from "react-router-dom";
import { completeMockPayment } from "../apis/paymentApi";
import { getApiErrorMessage } from "../../shared/apis/apiError";

export default function MockPayment() {
  const [searchParams] = useSearchParams();
  const navigate = useNavigate();
  const gatewayTransactionId = searchParams.get("txnRef");
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const finishPayment = async (succeed: boolean) => {
    if (!gatewayTransactionId || isSubmitting) return;

    setIsSubmitting(true);
    setError(null);
    try {
      await completeMockPayment(gatewayTransactionId, succeed);
      navigate(
        `/payment-result?txnRef=${encodeURIComponent(gatewayTransactionId)}`,
        { replace: true },
      );
    } catch (requestError) {
      setError(
        getApiErrorMessage(
          requestError,
          "Không thể hoàn tất thanh toán giả lập. Vui lòng thử lại.",
        ),
      );
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <main className="mx-auto flex min-h-[70vh] w-full max-w-xl items-center justify-center px-6 py-24">
      <section className="w-full rounded-2xl border border-outline-variant/20 bg-surface-container-low p-8 text-center shadow-xl">
        <span className="material-symbols-outlined text-5xl text-secondary">
          developer_mode
        </span>
        <h1 className="mt-4 font-headline text-3xl font-bold">
          Thanh toán giả lập
        </h1>
        <p className="mt-3 text-on-surface-variant">
          Chỉ dùng trong môi trường phát triển — lựa chọn kết quả mô phỏng, không có giao dịch
          hoặc khoản tiền thật.
        </p>

        {gatewayTransactionId ? (
          <p className="mt-5 break-all rounded-lg bg-surface-container-high px-4 py-3 font-mono text-xs text-on-surface-variant">
            Mã giao dịch: {gatewayTransactionId}
          </p>
        ) : (
          <p className="mt-5 text-sm text-red-400">
            Không tìm thấy mã giao dịch.
          </p>
        )}

        {error && (
          <p role="alert" className="mt-4 text-sm text-red-400">
            {error}
          </p>
        )}

        <div className="mt-7 grid gap-3 sm:grid-cols-2">
          <button
            type="button"
            disabled={!gatewayTransactionId || isSubmitting}
            onClick={() => void finishPayment(true)}
            className="rounded-xl bg-emerald-600 px-5 py-3 font-semibold text-white transition hover:bg-emerald-500 disabled:cursor-not-allowed disabled:opacity-50"
          >
            Mô phỏng thành công
          </button>
          <button
            type="button"
            disabled={!gatewayTransactionId || isSubmitting}
            onClick={() => void finishPayment(false)}
            className="rounded-xl border border-red-500/40 bg-red-500/10 px-5 py-3 font-semibold text-red-300 transition hover:bg-red-500/20 disabled:cursor-not-allowed disabled:opacity-50"
          >
            Mô phỏng thất bại
          </button>
        </div>

        {isSubmitting && (
          <p className="mt-4 text-sm text-on-surface-variant">
            Đang cập nhật kết quả…
          </p>
        )}
      </section>
    </main>
  );
}
