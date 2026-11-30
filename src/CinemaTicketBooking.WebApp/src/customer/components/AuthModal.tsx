import * as Dialog from "@radix-ui/react-dialog";
import { isAxiosError } from "axios";
import { useRef, useState } from "react";
import {
  forgotPassword,
  login,
  register,
  resetPasswordWithOtp,
  verifyRegisterOtp,
} from "../../shared/apis/authApi";
import { useToast } from "../../shared/contexts/ToastContext";
import { useAuthStore } from "../../shared/stores/auth-store";

type AuthModalProps = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
};

type AuthFormValues = {
  name: string;
  email: string;
  phoneNumber: string;
  password: string;
};

function emptyForm(): AuthFormValues {
  return {
    name: "",
    email: "",
    phoneNumber: "",
    password: "",
  };
}

function parseErrorMessage(error: unknown): string | null {
  if (!isAxiosError(error) || !error.response?.data) {
    return null;
  }

  const payload = error.response.data as {
    title?: string;
    detail?: string;
    message?: string;
    errors?: string[] | Record<string, string[]>;
  };

  if (payload.detail) return payload.detail;
  if (payload.title) return payload.title;
  if (payload.message) return payload.message;
  if (Array.isArray(payload.errors) && payload.errors.length > 0) {
    return payload.errors[0] ?? null;
  }
  if (payload.errors && typeof payload.errors === "object") {
    const firstFieldErrors = Object.values(payload.errors).find(
      (messages) => messages.length > 0,
    );
    return firstFieldErrors?.[0] ?? null;
  }
  return null;
}

function resolveBackendUrl(path: string): string {
  const baseUrl = import.meta.env.VITE_API_BASE_URL ?? window.location.origin;
  return new URL(path, baseUrl).toString();
}

function AuthModal({ open, onOpenChange }: AuthModalProps) {
  const loginStore = useAuthStore((state) => state.login);
  const user = useAuthStore((state) => state.user);
  const { success: toastSuccess, error: toastError } = useToast();

  const [isSignup, setIsSignup] = useState(false);
  const [isForgotPassword, setIsForgotPassword] = useState(false);

  // OTP Đăng ký
  const [isRegisterOtpSent, setIsRegisterOtpSent] = useState(false);
  const [registerOtp, setRegisterOtp] = useState<string[]>(Array(6).fill(""));
  const [regPassword, setRegPassword] = useState("");
  const [confirmRegPassword, setConfirmRegPassword] = useState("");
  const registerOtpRefs = useRef<(HTMLInputElement | null)[]>([]);

  // OTP Quên mật khẩu
  const [isForgotOtpSent, setIsForgotOtpSent] = useState(false);
  const [forgotOtp, setForgotOtp] = useState<string[]>(Array(6).fill(""));
  const [forgotEmail, setForgotEmail] = useState("");
  const [newPassword, setNewPassword] = useState("");
  const [confirmNewPassword, setConfirmNewPassword] = useState("");
  const forgotOtpRefs = useRef<(HTMLInputElement | null)[]>([]);

  const [authForm, setAuthForm] = useState<AuthFormValues>(emptyForm);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [submitError, setSubmitError] = useState<string | null>(null);
  const [submitSuccess, setSubmitSuccess] = useState<string | null>(null);

  const [prevOpen, setPrevOpen] = useState(open);
  if (open !== prevOpen) {
    setPrevOpen(open);
    if (!open) {
      resetAllState();
    }
  }

  function resetAllState() {
    setIsSignup(false);
    setIsForgotPassword(false);
    setIsRegisterOtpSent(false);
    setRegisterOtp(Array(6).fill(""));
    setRegPassword("");
    setConfirmRegPassword("");
    setIsForgotOtpSent(false);
    setForgotOtp(Array(6).fill(""));
    setForgotEmail("");
    setNewPassword("");
    setConfirmNewPassword("");
    setAuthForm(emptyForm());
    setSubmitError(null);
    setSubmitSuccess(null);
    setIsSubmitting(false);
  }

  const onAuthInputChange = (field: keyof AuthFormValues, value: string) => {
    setAuthForm((prev) => ({ ...prev, [field]: value }));
  };

  const handleOtpChange = (
    index: number,
    value: string,
    otpState: string[],
    setOtpState: React.Dispatch<React.SetStateAction<string[]>>,
    refs: React.MutableRefObject<(HTMLInputElement | null)[]>,
  ) => {
    if (!/^\d*$/.test(value)) return;
    const newOtp = [...otpState];
    newOtp[index] = value.slice(-1);
    setOtpState(newOtp);

    if (value && index < 5) {
      refs.current[index + 1]?.focus();
    }
  };

  const handleOtpKeyDown = (
    index: number,
    e: React.KeyboardEvent<HTMLInputElement>,
    otpState: string[],
    refs: React.MutableRefObject<(HTMLInputElement | null)[]>,
  ) => {
    if (e.key === "Backspace" && !otpState[index] && index > 0) {
      refs.current[index - 1]?.focus();
    }
  };

  const handleOtpPaste = (
    e: React.ClipboardEvent<HTMLInputElement>,
    setOtpState: React.Dispatch<React.SetStateAction<string[]>>,
    refs: React.MutableRefObject<(HTMLInputElement | null)[]>,
  ) => {
    e.preventDefault();
    const pastedData = e.clipboardData.getData("text").trim();
    if (/^\d{6}$/.test(pastedData)) {
      setOtpState(pastedData.split(""));
      refs.current[5]?.focus();
    }
  };

  const onSubmitAuthForm = async (event: React.FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    setSubmitError(null);
    setSubmitSuccess(null);

    if (isSignup) {
      if (
        !authForm.name.trim() ||
        !authForm.email.trim() ||
        !authForm.phoneNumber.trim()
      ) {
        const msg = "Vui lòng nhập đầy đủ Họ tên, Email và Số điện thoại.";
        setSubmitError(msg);
        toastError(msg);
        return;
      }

      setIsSubmitting(true);
      try {
        await register({
          email: authForm.email.trim(),
          fullName: authForm.name.trim(),
          phoneNumber: authForm.phoneNumber.trim(),
        });

        const msg = "Đã gửi mã OTP đăng ký. Vui lòng kiểm tra email!";
        setSubmitSuccess(msg);
        toastSuccess(msg);
        setIsRegisterOtpSent(true);
      } catch (error) {
        const msg =
          parseErrorMessage(error) ?? "Không thể gửi mã xác thực đăng ký.";
        setSubmitError(msg);
        toastError(msg);
      } finally {
        setIsSubmitting(false);
      }
      return;
    }

    if (!authForm.email.trim() || !authForm.password.trim()) {
      const msg = "Vui lòng nhập email và mật khẩu.";
      setSubmitError(msg);
      toastError(msg);
      return;
    }

    setIsSubmitting(true);
    try {
      const authResponse = await login({
        email: authForm.email.trim(),
        password: authForm.password,
      });

      loginStore(authResponse);
      const msg = "Đăng nhập thành công.";
      setSubmitSuccess(msg);
      toastSuccess(msg);
      onOpenChange(false);
    } catch (error) {
      const msg = parseErrorMessage(error) ?? "Không thể xác thực tài khoản.";
      setSubmitError(msg);
      toastError(msg);
    } finally {
      setIsSubmitting(false);
    }
  };

  const onVerifyRegisterOtp = async (
    event: React.FormEvent<HTMLFormElement>,
  ) => {
    event.preventDefault();
    setSubmitError(null);
    setSubmitSuccess(null);

    const fullOtp = registerOtp.join("");
    if (fullOtp.length < 6) {
      const msg = "Vui lòng nhập đủ 6 số OTP.";
      setSubmitError(msg);
      toastError(msg);
      return;
    }
    if (!regPassword) {
      const msg = "Vui lòng nhập mật khẩu.";
      setSubmitError(msg);
      toastError(msg);
      return;
    }
    if (regPassword !== confirmRegPassword) {
      const msg = "Mật khẩu xác nhận không khớp.";
      setSubmitError(msg);
      toastError(msg);
      return;
    }

    setIsSubmitting(true);
    try {
      if (typeof verifyRegisterOtp === "function") {
        await verifyRegisterOtp({
          email: authForm.email.trim(),
          otp: fullOtp,
          password: regPassword,
        });
      }

      const msg = "Tạo tài khoản thành công! Vui lòng đăng nhập.";
      setSubmitSuccess(msg);
      toastSuccess(msg);

      setTimeout(() => {
        setIsSignup(false);
        setIsRegisterOtpSent(false);
        setRegisterOtp(Array(6).fill(""));
        setRegPassword("");
        setConfirmRegPassword("");
        setAuthForm(emptyForm());
      }, 1500);
    } catch (error) {
      const msg =
        parseErrorMessage(error) ?? "Mã OTP không chính xác hoặc đã hết hạn.";
      setSubmitError(msg);
      toastError(msg);
    } finally {
      setIsSubmitting(false);
    }
  };

  const onRequestForgotOtp = async (
    event: React.FormEvent<HTMLFormElement>,
  ) => {
    event.preventDefault();
    setSubmitError(null);
    setSubmitSuccess(null);

    if (!forgotEmail.trim()) {
      const msg = "Vui lòng nhập email để nhận mã OTP đặt lại mật khẩu.";
      setSubmitError(msg);
      toastError(msg);
      return;
    }

    setIsSubmitting(true);
    try {
      await forgotPassword({ email: forgotEmail.trim() });
      const msg = "Mã OTP đã được gửi đến email của bạn.";
      setSubmitSuccess(msg);
      toastSuccess(msg);
      setIsForgotOtpSent(true);
    } catch (error) {
      const msg =
        parseErrorMessage(error) ?? "Không thể gửi mã đặt lại mật khẩu.";
      setSubmitError(msg);
      toastError(msg);
    } finally {
      setIsSubmitting(false);
    }
  };

  const onVerifyForgotOtpAndReset = async (
    event: React.FormEvent<HTMLFormElement>,
  ) => {
    event.preventDefault();
    setSubmitError(null);
    setSubmitSuccess(null);

    const fullOtp = forgotOtp.join("");
    if (fullOtp.length < 6) {
      const msg = "Vui lòng nhập đủ 6 số OTP.";
      setSubmitError(msg);
      toastError(msg);
      return;
    }
    if (!newPassword) {
      const msg = "Vui lòng nhập mật khẩu mới.";
      setSubmitError(msg);
      toastError(msg);
      return;
    }
    if (newPassword !== confirmNewPassword) {
      const msg = "Mật khẩu xác nhận không khớp.";
      setSubmitError(msg);
      toastError(msg);
      return;
    }

    setIsSubmitting(true);
    try {
      if (typeof resetPasswordWithOtp === "function") {
        await resetPasswordWithOtp({
          email: forgotEmail.trim(),
          otp: fullOtp,
          newPassword: newPassword,
        });
      }

      const msg = "Đặt lại mật khẩu thành công! Vui lòng đăng nhập.";
      setSubmitSuccess(msg);
      toastSuccess(msg);

      setTimeout(() => {
        setIsForgotPassword(false);
        setIsForgotOtpSent(false);
        setForgotOtp(Array(6).fill(""));
        setNewPassword("");
        setConfirmNewPassword("");
      }, 1500);
    } catch (error) {
      const msg =
        parseErrorMessage(error) ?? "Xác thực OTP thất bại hoặc đã hết hạn.";
      setSubmitError(msg);
      toastError(msg);
    } finally {
      setIsSubmitting(false);
    }
  };

  const onToggleSignup = () => {
    setIsForgotPassword(false);
    setIsForgotOtpSent(false);
    setIsRegisterOtpSent(false);
    setSubmitError(null);
    setSubmitSuccess(null);
    setIsSignup((prev) => !prev);
  };

  return (
    <Dialog.Root open={open} onOpenChange={onOpenChange}>
      <Dialog.Portal>
        <Dialog.Overlay className="auth-modal-overlay fixed inset-0 z-[90] bg-black/70 backdrop-blur-sm" />
        {/* Ẩn scrollbar bằng Tailwind Arbitrary Classes */}
        <Dialog.Content className="auth-modal-content fixed left-1/2 top-1/2 z-[100] max-h-[90vh] w-[95vw] max-w-5xl -translate-x-1/2 -translate-y-1/2 overflow-y-auto rounded-lg border border-outline-variant/20 bg-surface-container-low text-on-background shadow-2xl focus:outline-none [scrollbar-width:none] [-ms-overflow-style:none] [&::-webkit-scrollbar]:hidden">
          <Dialog.Close
            className="absolute right-4 top-4 z-20 text-on-surface-variant transition-colors hover:text-secondary sm:right-6 sm:top-6"
            aria-label="Đóng"
          >
            <span className="material-symbols-outlined text-2xl sm:text-3xl">
              close
            </span>
          </Dialog.Close>
          <Dialog.Description className="text-xs text-on-surface-variant"></Dialog.Description>

          <div className="grid grid-cols-1 lg:grid-cols-2">
            {/* Banner Desktop */}
            <div
              className={`relative hidden flex-col overflow-hidden bg-surface-container-highest p-8 transition-transform duration-500 ease-in-out lg:flex lg:p-12 ${
                isSignup ? "lg:translate-x-full" : "lg:translate-x-0"
              }`}
            >
              <img
                src="https://images.unsplash.com/photo-1489599849927-2ee91cede3ba?auto=format&fit=crop&w=1200&q=80"
                alt="Neon cinema ambiance background"
                className="absolute inset-0 h-full w-full object-cover opacity-20"
              />
              <div className="absolute inset-0 bg-gradient-to-br from-[#0b0e14]/85 via-[#10131a]/70 to-[#0b0e14]/90" />
              <div className="absolute -right-24 top-12 h-56 w-56 rounded-full bg-secondary/20 blur-[110px]" />
              <div className="absolute bottom-12 -left-24 h-56 w-56 rounded-full bg-primary/20 blur-[110px]" />

              <div className="relative z-20">
                <h1 className="mb-2 font-headline text-3xl font-black uppercase tracking-widest text-primary drop-shadow-[0_0_8px_rgba(0,244,254,0.5)] lg:text-4xl">
                  VCINEMA
                </h1>
                <p className="font-label text-xs uppercase tracking-[0.2em] text-on-surface-variant sm:text-sm">
                  Trải nghiệm điện ảnh số
                </p>
              </div>

              <div className="relative z-20 mt-12 lg:mt-20">
                <blockquote className="max-w-md">
                  <span className="material-symbols-outlined mb-2 text-3xl text-secondary sm:text-4xl">
                    format_quote
                  </span>
                  <p className="font-headline text-2xl font-light italic leading-snug text-on-surface lg:text-3xl">
                    "Điện ảnh là câu chuyện của những gì trong khuôn hình và
                    ngoài khuôn hình."
                  </p>
                  <footer className="mt-4 text-xs uppercase tracking-widest text-outline">
                    Martin Scorsese
                  </footer>
                </blockquote>
              </div>

              <div className="relative z-20 mt-auto pt-8">
                <p className="mb-4 text-sm text-on-surface-variant/80">
                  {isSignup
                    ? "Bạn đã là thành viên của Vicinema?"
                    : "Bạn chưa có tài khoản Vicinema?"}
                </p>
                <button
                  type="button"
                  onClick={onToggleSignup}
                  className="group flex w-full items-center justify-center gap-3 border border-primary/50 bg-primary/10 px-8 py-3 text-[10px] font-bold uppercase tracking-[0.2em] text-primary transition-all hover:border-primary hover:bg-primary hover:text-on-primary active:scale-95"
                >
                  {isSignup ? "Đăng nhập" : "Đăng ký ngay"}
                  <span className="material-symbols-outlined text-base transition-transform group-hover:translate-x-1">
                    {isSignup ? "login" : "person_add"}
                  </span>
                </button>
              </div>
            </div>

            {/* Cột Form Nhập */}
            <div
              className={`relative flex flex-col justify-center overflow-hidden bg-surface-variant/40 p-4 backdrop-blur-xl transition-transform duration-500 ease-in-out sm:p-8 md:p-12 lg:p-16 ${
                isSignup ? "lg:-translate-x-full" : "lg:translate-x-0"
              }`}
            >
              <div className="relative min-h-[500px] overflow-hidden sm:min-h-[500px]">
                {/* 1. KHU VỰC ĐĂNG NHẬP / ĐĂNG KÝ */}
                <div
                  className={`absolute inset-0 transition-transform duration-500 ease-in-out ${
                    isForgotPassword ? "-translate-x-full" : "translate-x-0"
                  }`}
                >
                  <div className={`${isSignup ? "mb-4" : "mb-8 sm:mb-12"}`}>
                    <Dialog.Title className="font-headline text-xl font-bold text-on-surface sm:text-2xl">
                      {isSignup
                        ? isRegisterOtpSent
                          ? "Xác thực OTP & Tạo mật khẩu"
                          : "Tạo tài khoản"
                        : "Chào mừng trở lại"}
                    </Dialog.Title>
                  </div>

                  {/* FORM ĐĂNG KÝ - BƯỚC 2: VERIFY OTP */}
                  {isSignup && isRegisterOtpSent ? (
                    <form
                      className="space-y-4"
                      onSubmit={(event) => void onVerifyRegisterOtp(event)}
                    >
                      <p className="text-xs text-on-surface-variant">
                        Mã OTP gồm 6 chữ số đã được gửi đến email{" "}
                        <span className="font-bold text-primary">
                          {authForm.email}
                        </span>
                        .
                      </p>

                      <div>
                        <label className="mb-2 block text-[10px] font-bold uppercase tracking-widest text-outline">
                          Nhập mã OTP (6 số)
                        </label>
                        <div className="flex justify-between gap-1.5 sm:gap-2">
                          {registerOtp.map((digit, idx) => (
                            <input
                              key={idx}
                              ref={(el) => {
                                registerOtpRefs.current[idx] = el;
                              }}
                              type="text"
                              maxLength={1}
                              value={digit}
                              onChange={(e) =>
                                handleOtpChange(
                                  idx,
                                  e.target.value,
                                  registerOtp,
                                  setRegisterOtp,
                                  registerOtpRefs,
                                )
                              }
                              onKeyDown={(e) =>
                                handleOtpKeyDown(
                                  idx,
                                  e,
                                  registerOtp,
                                  registerOtpRefs,
                                )
                              }
                              onPaste={(e) =>
                                handleOtpPaste(
                                  e,
                                  setRegisterOtp,
                                  registerOtpRefs,
                                )
                              }
                              className="h-10 w-full max-w-[48px] rounded border-b-2 border-outline-variant bg-surface-container-low text-center text-base font-bold text-primary transition-all focus:border-secondary focus:outline-none sm:h-12 sm:text-lg"
                            />
                          ))}
                        </div>
                      </div>

                      <div>
                        <label className="mb-1 block text-[10px] font-bold uppercase tracking-widest text-outline">
                          Tạo Mật khẩu
                        </label>
                        <input
                          className="w-full border-b-2 border-outline-variant bg-surface-container-low px-3 py-1.5 text-sm text-on-surface placeholder:text-outline/40 transition-all focus:border-secondary focus:outline-none sm:px-4 sm:py-2"
                          placeholder="••••••••"
                          type="password"
                          autoComplete="new-password"
                          value={regPassword}
                          onChange={(e) => setRegPassword(e.target.value)}
                        />
                      </div>

                      <div>
                        <label className="mb-1 block text-[10px] font-bold uppercase tracking-widest text-outline">
                          Xác nhận Mật khẩu
                        </label>
                        <input
                          className="w-full border-b-2 border-outline-variant bg-surface-container-low px-3 py-1.5 text-sm text-on-surface placeholder:text-outline/40 transition-all focus:border-secondary focus:outline-none sm:px-4 sm:py-2"
                          placeholder="••••••••"
                          type="password"
                          autoComplete="new-password"
                          value={confirmRegPassword}
                          onChange={(e) =>
                            setConfirmRegPassword(e.target.value)
                          }
                        />
                      </div>

                      {submitError && (
                        <p className="rounded border border-red-400/30 bg-red-500/10 px-3 py-2 text-xs text-red-200">
                          {submitError}
                        </p>
                      )}
                      {submitSuccess && (
                        <p className="rounded border border-emerald-400/30 bg-emerald-500/10 px-3 py-2 text-xs text-emerald-200">
                          {submitSuccess}
                        </p>
                      )}

                      <button
                        type="submit"
                        disabled={isSubmitting}
                        className="flex w-full items-center justify-center gap-2 bg-gradient-to-r from-primary to-primary-container py-3 font-headline text-xs font-bold uppercase tracking-widest text-on-primary transition-all hover:shadow-[0_0_20px_rgba(97,180,254,0.4)] active:scale-[0.98] sm:text-sm"
                      >
                        {isSubmitting
                          ? "Đang xác thực..."
                          : "Xác nhận & Hoàn tất"}
                        <span className="material-symbols-outlined text-base sm:text-lg">
                          {isSubmitting ? "progress_activity" : "check_circle"}
                        </span>
                      </button>

                      <button
                        type="button"
                        onClick={() => setIsRegisterOtpSent(false)}
                        className="inline-flex items-center gap-1 text-xs font-bold uppercase tracking-widest text-primary hover:text-secondary"
                      >
                        <span className="material-symbols-outlined text-base">
                          arrow_back
                        </span>
                        Sửa thông tin
                      </button>
                    </form>
                  ) : (
                    /* FORM ĐĂNG NHẬP / FORM ĐĂNG KÝ BƯỚC 1 */
                    <form
                      className="space-y-4 sm:space-y-6"
                      onSubmit={(event) => void onSubmitAuthForm(event)}
                    >
                      <div className="space-y-3 sm:space-y-4">
                        {isSignup && (
                          <div>
                            <label className="mb-1 block text-[10px] font-bold uppercase tracking-widest text-outline">
                              Họ và tên
                            </label>
                            <input
                              className="w-full border-b-2 border-outline-variant bg-surface-container-low px-3 py-1.5 text-sm text-on-surface placeholder:text-outline/40 transition-all focus:border-secondary focus:outline-none sm:px-4"
                              placeholder="Nguyễn Văn A"
                              type="text"
                              autoComplete="name"
                              value={authForm.name}
                              onChange={(event) =>
                                onAuthInputChange("name", event.target.value)
                              }
                            />
                          </div>
                        )}

                        <div>
                          <label className="mb-1 block text-[10px] font-bold uppercase tracking-widest text-outline">
                            Địa chỉ email
                          </label>
                          <input
                            className={`w-full border-b-2 border-outline-variant bg-surface-container-low px-3 text-sm text-on-surface placeholder:text-outline/40 transition-all focus:border-secondary focus:outline-none sm:px-4 ${
                              isSignup ? "py-1.5" : "py-2.5 sm:py-3"
                            }`}
                            placeholder="ban@email.com"
                            type="email"
                            autoComplete="email"
                            value={authForm.email}
                            onChange={(event) =>
                              onAuthInputChange("email", event.target.value)
                            }
                          />
                        </div>

                        {isSignup && (
                          <div>
                            <label className="mb-1 block text-[10px] font-bold uppercase tracking-widest text-outline">
                              Số điện thoại
                            </label>
                            <input
                              className="w-full border-b-2 border-outline-variant bg-surface-container-low px-3 py-1.5 text-sm text-on-surface placeholder:text-outline/40 transition-all focus:border-secondary focus:outline-none sm:px-4"
                              placeholder="09xxxxxxxx"
                              type="tel"
                              autoComplete="tel"
                              value={authForm.phoneNumber}
                              onChange={(event) =>
                                onAuthInputChange(
                                  "phoneNumber",
                                  event.target.value,
                                )
                              }
                            />
                          </div>
                        )}

                        {!isSignup && (
                          <div>
                            <div className="mb-1 flex items-end justify-between">
                              <label className="text-[10px] font-bold uppercase tracking-widest text-outline">
                                Mật khẩu
                              </label>
                              <button
                                type="button"
                                onClick={() => setIsForgotPassword(true)}
                                className="text-[10px] font-bold uppercase tracking-widest text-primary transition-colors hover:text-secondary"
                              >
                                Quên mật khẩu?
                              </button>
                            </div>
                            <input
                              className="w-full border-b-2 border-outline-variant bg-surface-container-low px-3 py-2.5 text-sm text-on-surface placeholder:text-outline/40 transition-all focus:border-secondary focus:outline-none sm:px-4 sm:py-3"
                              placeholder="••••••••"
                              type="password"
                              autoComplete="current-password"
                              value={authForm.password}
                              onChange={(event) =>
                                onAuthInputChange(
                                  "password",
                                  event.target.value,
                                )
                              }
                            />
                          </div>
                        )}
                      </div>

                      <div className="space-y-3 pt-2 sm:space-y-4 sm:pt-4">
                        {submitError && (
                          <p className="rounded border border-red-400/30 bg-red-500/10 px-3 py-2 text-xs text-red-200">
                            {submitError}
                          </p>
                        )}
                        {submitSuccess && (
                          <p className="rounded border border-emerald-400/30 bg-emerald-500/10 px-3 py-2 text-xs text-emerald-200">
                            {submitSuccess}
                          </p>
                        )}

                        <button
                          type="submit"
                          disabled={isSubmitting}
                          className={`flex w-full items-center justify-center gap-2 bg-gradient-to-r from-primary to-primary-container font-headline text-xs font-bold uppercase tracking-widest text-on-primary transition-all hover:shadow-[0_0_20px_rgba(97,180,254,0.4)] active:scale-[0.98] sm:text-sm ${
                            isSignup ? "py-2.5 sm:py-3" : "py-3 sm:py-4"
                          }`}
                        >
                          {isSubmitting
                            ? "Đang xử lý..."
                            : isSignup
                              ? "Gửi mã OTP đăng ký"
                              : "Đăng nhập"}
                          <span className="material-symbols-outlined text-base sm:text-lg">
                            {isSubmitting
                              ? "progress_activity"
                              : isSignup
                                ? "send"
                                : "arrow_forward"}
                          </span>
                        </button>

                        <div className="flex items-center gap-3 py-1 sm:gap-4 sm:py-2">
                          <div className="h-px flex-1 bg-outline-variant/30" />
                          <span className="text-[9px] font-bold uppercase tracking-[0.15em] text-outline sm:text-[10px] sm:tracking-[0.2em]">
                            hoặc tiếp tục với
                          </span>
                          <div className="h-px flex-1 bg-outline-variant/30" />
                        </div>

                        <div className="grid grid-cols-2 gap-2.5 sm:gap-4">
                          <button
                            type="button"
                            onClick={() => {
                              const currentUrl =
                                window.location.pathname +
                                window.location.search;
                              const sessionId = user?.id || "";
                              window.location.assign(
                                resolveBackendUrl(
                                  `/api/auth/external/google?returnUrl=${encodeURIComponent(
                                    currentUrl,
                                  )}&sessionId=${sessionId}`,
                                ),
                              );
                            }}
                            className="flex items-center justify-center gap-2 border border-outline-variant/30 px-2 py-2.5 text-[10px] font-bold uppercase tracking-widest transition-colors hover:bg-surface-container-highest sm:px-4 sm:py-3"
                          >
                            Google
                          </button>
                          <button
                            type="button"
                            onClick={() => {
                              const currentUrl =
                                window.location.pathname +
                                window.location.search;
                              const sessionId = user?.id || "";
                              window.location.assign(
                                resolveBackendUrl(
                                  `/api/auth/external/facebook?returnUrl=${encodeURIComponent(
                                    currentUrl,
                                  )}&sessionId=${sessionId}`,
                                ),
                              );
                            }}
                            className="flex items-center justify-center gap-2 border border-outline-variant/30 px-2 py-2.5 text-[10px] font-bold uppercase tracking-widest transition-colors hover:bg-surface-container-highest sm:px-4 sm:py-3"
                          >
                            Facebook
                          </button>
                        </div>

                        <p className="pt-2 text-center text-xs text-outline lg:hidden">
                          {isSignup ? "Đã có tài khoản?" : "Chưa có tài khoản?"}{" "}
                          <button
                            type="button"
                            onClick={onToggleSignup}
                            className="font-bold uppercase tracking-wider text-primary transition-colors hover:text-secondary"
                          >
                            {isSignup ? "Đăng nhập" : "Đăng ký"}
                          </button>
                        </p>
                      </div>
                    </form>
                  )}
                </div>

                {/* 2. KHU VỰC QUÊN MẬT KHẨU (VERIFY OTP) */}
                <div
                  className={`absolute inset-0 transition-transform duration-500 ease-in-out ${
                    isForgotPassword ? "translate-x-0" : "translate-x-full"
                  }`}
                >
                  <h3 className="font-headline text-xl font-bold text-on-surface sm:text-2xl">
                    {isForgotOtpSent
                      ? "Xác nhận OTP & Đổi Mật Khẩu"
                      : "Quên mật khẩu"}
                  </h3>
                  <p className="mt-1.5 text-xs text-on-surface-variant sm:mt-2 sm:text-sm">
                    {isForgotOtpSent
                      ? `Mã OTP gồm 6 chữ số đã được gửi tới ${forgotEmail}. Vui lòng nhập mã để đặt lại mật khẩu.`
                      : "Nhập email đăng ký. Chúng tôi sẽ gửi mã OTP xác thực tới email của bạn."}
                  </p>

                  {!isForgotOtpSent ? (
                    <form
                      className="mt-6 space-y-4 sm:mt-8 sm:space-y-6"
                      onSubmit={(event) => void onRequestForgotOtp(event)}
                    >
                      <div>
                        <label className="mb-1.5 block text-[10px] font-bold uppercase tracking-widest text-outline">
                          Địa chỉ email
                        </label>
                        <input
                          className="w-full border-b-2 border-outline-variant bg-surface-container-low px-3 py-2 text-sm text-on-surface placeholder:text-outline/40 transition-all focus:border-secondary focus:outline-none sm:px-4"
                          placeholder="ban@email.com"
                          type="email"
                          autoComplete="email"
                          value={forgotEmail}
                          onChange={(event) =>
                            setForgotEmail(event.target.value)
                          }
                        />
                      </div>

                      {submitError && (
                        <p className="rounded border border-red-400/30 bg-red-500/10 px-3 py-2 text-xs text-red-200">
                          {submitError}
                        </p>
                      )}
                      {submitSuccess && (
                        <p className="rounded border border-emerald-400/30 bg-emerald-500/10 px-3 py-2 text-xs text-emerald-200">
                          {submitSuccess}
                        </p>
                      )}

                      <button
                        type="submit"
                        disabled={isSubmitting}
                        className="flex w-full items-center justify-center gap-2 bg-gradient-to-r from-primary to-primary-container py-3 font-headline text-xs font-bold uppercase tracking-widest text-on-primary transition-all hover:shadow-[0_0_20px_rgba(97,180,254,0.4)] active:scale-[0.98] sm:text-sm"
                      >
                        {isSubmitting ? "Đang gửi..." : "Gửi mã OTP"}
                        <span className="material-symbols-outlined text-base sm:text-lg">
                          {isSubmitting ? "progress_activity" : "send"}
                        </span>
                      </button>
                    </form>
                  ) : (
                    <form
                      className="mt-4 space-y-3 sm:mt-6 sm:space-y-4"
                      onSubmit={(event) =>
                        void onVerifyForgotOtpAndReset(event)
                      }
                    >
                      <div>
                        <label className="mb-2 block text-[10px] font-bold uppercase tracking-widest text-outline">
                          Mã xác nhận OTP (6 số)
                        </label>
                        <div className="flex justify-between gap-1.5 sm:gap-2">
                          {forgotOtp.map((digit, idx) => (
                            <input
                              key={idx}
                              ref={(el) => {
                                forgotOtpRefs.current[idx] = el;
                              }}
                              type="text"
                              maxLength={1}
                              value={digit}
                              onChange={(e) =>
                                handleOtpChange(
                                  idx,
                                  e.target.value,
                                  forgotOtp,
                                  setForgotOtp,
                                  forgotOtpRefs,
                                )
                              }
                              onKeyDown={(e) =>
                                handleOtpKeyDown(
                                  idx,
                                  e,
                                  forgotOtp,
                                  forgotOtpRefs,
                                )
                              }
                              onPaste={(e) =>
                                handleOtpPaste(e, setForgotOtp, forgotOtpRefs)
                              }
                              className="h-10 w-full max-w-[48px] rounded border-b-2 border-outline-variant bg-surface-container-low text-center text-base font-bold text-primary transition-all focus:border-secondary focus:outline-none sm:h-12 sm:text-lg"
                            />
                          ))}
                        </div>
                      </div>

                      <div>
                        <label className="mb-1 block text-[10px] font-bold uppercase tracking-widest text-outline">
                          Mật khẩu mới
                        </label>
                        <input
                          className="w-full border-b-2 border-outline-variant bg-surface-container-low px-3 py-1.5 text-sm text-on-surface placeholder:text-outline/40 transition-all focus:border-secondary focus:outline-none sm:px-4 sm:py-2"
                          placeholder="••••••••"
                          type="password"
                          value={newPassword}
                          onChange={(e) => setNewPassword(e.target.value)}
                        />
                      </div>

                      <div>
                        <label className="mb-1 block text-[10px] font-bold uppercase tracking-widest text-outline">
                          Xác nhận mật khẩu mới
                        </label>
                        <input
                          className="w-full border-b-2 border-outline-variant bg-surface-container-low px-3 py-1.5 text-sm text-on-surface placeholder:text-outline/40 transition-all focus:border-secondary focus:outline-none sm:px-4 sm:py-2"
                          placeholder="••••••••"
                          type="password"
                          value={confirmNewPassword}
                          onChange={(e) =>
                            setConfirmNewPassword(e.target.value)
                          }
                        />
                      </div>

                      {submitError && (
                        <p className="rounded border border-red-400/30 bg-red-500/10 px-3 py-2 text-xs text-red-200">
                          {submitError}
                        </p>
                      )}
                      {submitSuccess && (
                        <p className="rounded border border-emerald-400/30 bg-emerald-500/10 px-3 py-2 text-xs text-emerald-200">
                          {submitSuccess}
                        </p>
                      )}

                      <button
                        type="submit"
                        disabled={isSubmitting}
                        className="flex w-full items-center justify-center gap-2 bg-gradient-to-r from-primary to-primary-container py-3 font-headline text-xs font-bold uppercase tracking-widest text-on-primary transition-all hover:shadow-[0_0_20px_rgba(97,180,254,0.4)] active:scale-[0.98] sm:text-sm"
                      >
                        {isSubmitting
                          ? "Đang xử lý..."
                          : "Xác nhận & Đổi mật khẩu"}
                        <span className="material-symbols-outlined text-base sm:text-lg">
                          {isSubmitting ? "progress_activity" : "check_circle"}
                        </span>
                      </button>
                    </form>
                  )}

                  <div className="mt-4 flex items-center justify-between">
                    <button
                      type="button"
                      onClick={() => {
                        setIsForgotPassword(false);
                        setIsForgotOtpSent(false);
                        setSubmitError(null);
                        setSubmitSuccess(null);
                      }}
                      className="inline-flex items-center gap-1 text-xs font-bold uppercase tracking-widest text-primary hover:text-secondary"
                    >
                      <span className="material-symbols-outlined text-base">
                        arrow_back
                      </span>
                      Quay lại đăng nhập
                    </button>

                    {isForgotOtpSent && (
                      <button
                        type="button"
                        onClick={() => {
                          setIsForgotOtpSent(false);
                          setForgotOtp(Array(6).fill(""));
                        }}
                        className="text-xs font-bold uppercase tracking-widest text-outline hover:text-on-surface"
                      >
                        Đổi email
                      </button>
                    )}
                  </div>
                </div>
              </div>
            </div>
          </div>
        </Dialog.Content>
      </Dialog.Portal>
    </Dialog.Root>
  );
}

export default AuthModal;
