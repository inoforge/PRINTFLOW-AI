import { zodResolver } from '@hookform/resolvers/zod'
import {
  ArrowDown,
  ArrowRight,
  Check,
  CheckCircle2,
  ChevronDown,
  Clock3,
  FileImage,
  FileText,
  LockKeyhole,
  Menu,
  Printer,
  ShieldCheck,
  Sparkles,
  Upload,
  X,
} from 'lucide-react'
import { lazy, Suspense, useEffect, useState } from 'react'
import type { FormEvent, ReactNode } from 'react'
import { useForm } from 'react-hook-form'
import { Link, Route, Routes, useNavigate, useParams } from 'react-router-dom'
import { z } from 'zod'
import {
  apiRequest,
  type AdminJob,
  type DocumentUpload,
  type JobReceipt,
  type PriceQuote,
  type PricingConfiguration,
} from './lib/api'

const JobConfirmation = lazy(() => import('./components/JobConfirmation'))

const orderSchema = z.object({
  customerName: z.string().trim().min(1, 'Enter your name').max(120),
  customerEmail: z.email('Enter a valid email address'),
  pageCount: z.coerce.number().int().min(1).max(500),
  copies: z.coerce.number().int().min(1).max(100),
  isColour: z.boolean(),
  paperSize: z.enum(['A4', 'A3', 'A5']),
  duplex: z.boolean(),
  orientation: z.enum(['Portrait', 'Landscape']),
})

type OrderValues = z.infer<typeof orderSchema>
type OrderInput = z.input<typeof orderSchema>

const initialValues: OrderValues = {
  customerName: '',
  customerEmail: '',
  pageCount: 1,
  copies: 1,
  isColour: false,
  paperSize: 'A4',
  duplex: false,
  orientation: 'Portrait',
}

function App() {
  return (
    <Routes>
      <Route path="/" element={<CustomerPortal />} />
      <Route path="/track/:reference" element={<TrackJob />} />
      <Route path="/track" element={<TrackJob />} />
      <Route path="/admin" element={<AdminPortal />} />
      <Route path="*" element={<NotFound />} />
    </Routes>
  )
}

function CustomerPortal() {
  const [file, setFile] = useState<File | null>(null)
  const [document, setDocument] = useState<DocumentUpload | null>(null)
  const [uploading, setUploading] = useState(false)
  const [uploadError, setUploadError] = useState('')
  const [quote, setQuote] = useState<PriceQuote | null>(null)
  const [receipt, setReceipt] = useState<JobReceipt | null>(null)
  const [submitting, setSubmitting] = useState(false)
  const [dragging, setDragging] = useState(false)
  const [menuOpen, setMenuOpen] = useState(false)
  const navigate = useNavigate()
  const form = useForm<OrderInput, undefined, OrderValues>({
    resolver: zodResolver(orderSchema),
    defaultValues: initialValues,
    mode: 'onChange',
  })
  const values = form.watch()

  useEffect(() => {
    const subscription = form.watch(() => setQuote(null))
    return () => subscription.unsubscribe()
  }, [form])

  const chooseFile = (selected?: File) => {
    if (!selected) return
    setFile(selected)
    setDocument(null)
    setQuote(null)
    setReceipt(null)
    setUploadError('')
  }

  const upload = async () => {
    if (!file) return
    setUploading(true)
    setUploadError('')
    const body = new FormData()
    body.append('file', file)
    try {
      const saved = await apiRequest<DocumentUpload>('/api/documents', {
        method: 'POST',
        body,
      })
      setDocument(saved)
    } catch (error) {
      setUploadError(messageOf(error))
    } finally {
      setUploading(false)
    }
  }

  const getQuote = form.handleSubmit(async (formValues) => {
    if (!document) return
    setUploadError('')
    setQuote(null)
    try {
      const nextQuote = await apiRequest<PriceQuote>('/api/quotes', {
        method: 'POST',
        body: JSON.stringify({ ...formValues, documentId: document.id }),
      })
      setQuote(nextQuote)
    } catch (error) {
      setUploadError(messageOf(error))
    }
  })

  const submitJob = form.handleSubmit(async (formValues) => {
    if (!document || !quote) return
    setSubmitting(true)
    setUploadError('')
    try {
      const job = await apiRequest<JobReceipt>('/api/jobs', {
        method: 'POST',
        headers: { 'Idempotency-Key': crypto.randomUUID() },
        body: JSON.stringify({ ...formValues, documentId: document.id }),
      })
      setReceipt(job)
    } catch (error) {
      setUploadError(messageOf(error))
    } finally {
      setSubmitting(false)
    }
  })

  return (
    <div className="app-shell">
      <header className="topbar">
        <Link className="brand" to="/" aria-label="PrintFlow home">
          <span className="brand-mark"><Printer size={19} strokeWidth={2.2} /></span>
          <span>printflow<span className="brand-ai">.ai</span></span>
        </Link>
        <nav className={`desktop-nav ${menuOpen ? 'mobile-nav-open' : ''}`} aria-label="Main navigation">
          <a href="#how-it-works" onClick={() => setMenuOpen(false)}>How it works</a>
          <a href="#services" onClick={() => setMenuOpen(false)}>Our services</a>
          <Link to="/track" onClick={() => setMenuOpen(false)}>Track a job</Link>
        </nav>
        <div className="topbar-actions">
          <span className="secure-note"><ShieldCheck size={15} /> Secure upload</span>
          <Link to="/admin" className="admin-link">Staff sign in <ArrowRight size={14} /></Link>
        </div>
        <button className="mobile-menu" aria-label="Toggle menu" aria-expanded={menuOpen} onClick={() => setMenuOpen((open) => !open)}><Menu size={20} /></button>
      </header>

      <main>
        <section className="hero-section">
          <div className="hero-copy">
            <div className="eyebrow"><span className="eyebrow-dot" /> YOUR PRINT SHOP, SIMPLIFIED</div>
            <h1>Print without<br />the <span>back and forth.</span></h1>
            <p className="hero-description">
              Upload your file, choose how it should look, and get a clear quote.
              We’ll take it from here.
            </p>
            <a href="#order" className="primary-button hero-button">
              Start a print job <ArrowDown size={16} />
            </a>
            <div className="hero-trust">
              <span><Check size={14} /> No account needed</span>
              <span><LockKeyhole size={13} /> Private by design</span>
            </div>
          </div>
          <div className="hero-art" aria-hidden="true">
            <div className="art-glow" />
            <div className="paper paper-back"><span /></div>
            <div className="paper paper-front">
              <div className="paper-brand"><span className="mini-mark"><Printer size={11} /></span> printflow</div>
              <div className="paper-title">A better<br />way to print.</div>
              <div className="paper-lines"><i /><i /><i /><i /></div>
              <div className="paper-stamp"><Check size={14} /></div>
              <div className="paper-footer">READY WHEN YOU ARE</div>
            </div>
            <div className="floating-badge badge-ready"><span><CheckCircle2 size={15} /></span><div><b>File received</b><small>Ready for review</small></div></div>
            <div className="floating-badge badge-price"><span className="price-spark"><Sparkles size={14} /></span><div><small>INSTANT ESTIMATE</small><b>Clear, upfront pricing</b></div></div>
            <div className="art-orbit orbit-one" />
            <div className="art-orbit orbit-two" />
          </div>
          <div className="hero-footnote"><span>01</span><span className="footnote-line" /> A smoother way to get it done</div>
        </section>

        <section className="order-section" id="order">
          <div className="section-intro">
            <span className="eyebrow">LET’S GET YOUR PAGES READY</span>
            <h2>Start your print job</h2>
            <p>Just a few details. We’ll show your price before you confirm.</p>
            <div className="steps">
              <div className={`step ${!document ? 'step-current' : 'step-done'}`}><span>{document ? <Check size={13} /> : '1'}</span><small>Upload</small></div>
              <i />
              <div className={`step ${document ? 'step-current' : ''}`}><span>2</span><small>Options</small></div>
              <i />
              <div className={`step ${quote ? 'step-current' : ''}`}><span>3</span><small>Confirm</small></div>
            </div>
            <div className="help-card">
              <span className="help-icon"><Clock3 size={17} /></span>
              <div><b>Need a hand?</b><p>Our team will review your request and reach out if anything needs a second look.</p></div>
            </div>
          </div>

          <div className="order-card">
            {receipt ? (
              <Suspense fallback={<div className="confirmation">Preparing your confirmation…</div>}>
                <JobConfirmation receipt={receipt} onTrack={() => navigate(`/track/${receipt.jobReference}`)} />
              </Suspense>
            ) : (
              <>
                <div className="card-heading">
                  <div><span className="card-step">STEP 01</span><h3>Your print details</h3></div>
                  <span className="optional-tag">ESTIMATE · NO PAYMENT YET</span>
                </div>

                <div
                  className={`upload-zone ${dragging ? 'is-dragging' : ''} ${document ? 'has-file' : ''}`}
                  onDragOver={(event) => { event.preventDefault(); setDragging(true) }}
                  onDragLeave={() => setDragging(false)}
                  onDrop={(event) => {
                    event.preventDefault()
                    setDragging(false)
                    chooseFile(event.dataTransfer.files[0])
                  }}
                >
                  <input
                    id="document-file"
                    className="visually-hidden"
                    type="file"
                    accept=".pdf,.docx,.jpg,.jpeg,.png,application/pdf,application/vnd.openxmlformats-officedocument.wordprocessingml.document,image/jpeg,image/png"
                    onChange={(event) => chooseFile(event.target.files?.[0])}
                  />
                  <label htmlFor="document-file" className="upload-target">
                    <span className="upload-icon">{document ? <CheckCircle2 size={21} /> : <Upload size={20} />}</span>
                    <span className="upload-copy">
                      <b>{document ? document.originalFileName : file ? file.name : 'Drop your file here, or browse'}</b>
                      <small>{document ? `${formatBytes(document.sizeBytes)} · safely uploaded` : file ? `${formatBytes(file.size)} · ready to upload` : 'PDF, DOCX, JPG or PNG · up to 25 MB'}</small>
                    </span>
                    {!document && <span className="browse-button">Browse files</span>}
                    {document && <span className="uploaded-check"><Check size={16} /></span>}
                  </label>
                  {file && !document && (
                    <button className="upload-action" type="button" onClick={upload} disabled={uploading}>
                      {uploading ? 'Uploading securely…' : 'Upload file'} <ArrowRight size={14} />
                    </button>
                  )}
                  {document && <p className="upload-status"><ShieldCheck size={13} /> Stored privately. Your file is not publicly accessible.</p>}
                </div>
                {!document && uploadError && <p className="form-alert" role="alert"><X size={15} />{uploadError}</p>}

                {document && (
                  <form onSubmit={getQuote} noValidate>
                    <div className="form-grid">
                      <label className="field field-wide">
                        <span>Your name</span>
                        <input {...form.register('customerName')} placeholder="e.g. Amina Mwinyi" autoComplete="name" />
                        {form.formState.errors.customerName && <small className="field-error">{form.formState.errors.customerName.message}</small>}
                      </label>
                      <label className="field field-wide">
                        <span>Email address</span>
                        <input {...form.register('customerEmail')} placeholder="you@example.com" type="email" autoComplete="email" />
                        {form.formState.errors.customerEmail && <small className="field-error">{form.formState.errors.customerEmail.message}</small>}
                      </label>
                      <label className="field">
                        <span>Pages <small>(confirm count)</small></span>
                        <input {...form.register('pageCount')} type="number" min={1} max={500} />
                        {form.formState.errors.pageCount && <small className="field-error">Enter 1–500 pages.</small>}
                      </label>
                      <label className="field">
                        <span>Copies</span>
                        <input {...form.register('copies')} type="number" min={1} max={100} />
                        {form.formState.errors.copies && <small className="field-error">Enter 1–100 copies.</small>}
                      </label>
                    </div>

                    <div className="choice-group">
                      <span className="group-label">Print in</span>
                      <div className="segmented-control">
                        <label className={!values.isColour ? 'selected' : ''}>
                          <input type="radio" checked={!values.isColour} onChange={() => form.setValue('isColour', false)} />
                          <span className="mono-chip">B/W</span> Black & white
                        </label>
                        <label className={values.isColour ? 'selected' : ''}>
                          <input type="radio" checked={values.isColour} onChange={() => form.setValue('isColour', true)} />
                          <span className="colour-chip" /> Full colour
                        </label>
                      </div>
                    </div>

                    <div className="form-grid compact-grid">
                      <label className="field">
                        <span>Paper size</span>
                        <span className="select-wrap"><select {...form.register('paperSize')}><option value="A4">A4 · Standard</option><option value="A3">A3 · Large</option><option value="A5">A5 · Compact</option></select><ChevronDown size={14} /></span>
                      </label>
                      <label className="field">
                        <span>Orientation</span>
                        <span className="select-wrap"><select {...form.register('orientation')}><option value="Portrait">Portrait</option><option value="Landscape">Landscape</option></select><ChevronDown size={14} /></span>
                      </label>
                    </div>

                    <div className="switch-row">
                      <div><b>Print on both sides</b><small>Uses fewer sheets for multi-page documents</small></div>
                      <label className="switch" aria-label="Print on both sides">
                        <input type="checkbox" {...form.register('duplex')} />
                        <span />
                      </label>
                    </div>

                    {uploadError && <p className="form-alert" role="alert"><X size={15} />{uploadError}</p>}

                    {quote ? (
                      <div className="quote-panel" aria-live="polite">
                        <div className="quote-top"><div><span>YOUR ESTIMATE</span><b>{formatMoney(quote.breakdown.total, quote.breakdown.currency)}</b></div><span className="quote-version">Pricing v{quote.breakdown.pricingVersion}</span></div>
                        <div className="quote-line"><span>Print · {Number(values.pageCount) * Number(values.copies)} pages</span><b>{formatMoney(quote.breakdown.printedPagesCharge, quote.breakdown.currency)}</b></div>
                        <div className="quote-line"><span>Paper · {quote.physicalSheets} sheets</span><b>{formatMoney(quote.breakdown.paperCharge, quote.breakdown.currency)}</b></div>
                        {quote.breakdown.subtotal > quote.breakdown.printedPagesCharge + quote.breakdown.paperCharge && <div className="quote-line"><span>Minimum order adjustment</span><b>{formatMoney(quote.breakdown.subtotal - quote.breakdown.printedPagesCharge - quote.breakdown.paperCharge, quote.breakdown.currency)}</b></div>}
                        <div className="quote-line"><span>Subtotal</span><b>{formatMoney(quote.breakdown.subtotal, quote.breakdown.currency)}</b></div>
                        {quote.breakdown.tax > 0 && <div className="quote-line"><span>Tax</span><b>{formatMoney(quote.breakdown.tax, quote.breakdown.currency)}</b></div>}
                        <p>This is a quote only. We won’t charge you or send your job to a printer.</p>
                        <button className="primary-button full-button" type="button" onClick={submitJob} disabled={submitting}>
                          {submitting ? 'Submitting…' : 'Confirm print request'} <ArrowRight size={16} />
                        </button>
                      </div>
                    ) : (
                      <button className="primary-button full-button" type="submit" disabled={!form.formState.isValid}>
                        Get my price <ArrowRight size={16} />
                      </button>
                    )}
                    <p className="form-footnote"><LockKeyhole size={12} /> Your file is processed securely. Payment is confirmed separately.</p>
                  </form>
                )}
              </>
            )}
          </div>
        </section>

        <section className="service-strip" id="services">
          <div><span className="strip-icon"><FileText size={17} /></span><div><b>Documents & reports</b><small>From a single page to a full pack</small></div></div>
          <div><span className="strip-icon photo-icon"><FileImage size={17} /></span><div><b>Photos & certificates</b><small>Handled with care and precision</small></div></div>
          <div><span className="strip-icon"><Sparkles size={17} /></span><div><b>Simple, upfront pricing</b><small>Know what to expect before you confirm</small></div></div>
        </section>

        <section className="how-section" id="how-it-works">
          <span className="eyebrow">THOUGHTFULLY SIMPLE</span>
          <h2>Three steps. <span>Zero guesswork.</span></h2>
          <div className="how-grid">
            <div className="how-card"><span className="how-number">01</span><span className="how-icon"><Upload size={19} /></span><h3>Send your file</h3><p>Upload a PDF, Word document, or image through our secure customer portal.</p></div>
            <div className="how-card"><span className="how-number">02</span><span className="how-icon"><Sparkles size={19} /></span><h3>Make it yours</h3><p>Choose your colour, paper size, number of copies, and print finish.</p></div>
            <div className="how-card"><span className="how-number">03</span><span className="how-icon"><Printer size={19} /></span><h3>We take it from here</h3><p>Review your quote, submit the request, and keep an eye on its progress.</p></div>
          </div>
        </section>
      </main>

      <footer className="footer">
        <Link className="brand footer-brand" to="/"><span className="brand-mark"><Printer size={17} /></span><span>printflow<span className="brand-ai">.ai</span></span></Link>
        <span>Smart printing, made simple.</span>
        <Link to="/track">Track a print job <ArrowRight size={13} /></Link>
        <small>© {new Date().getFullYear()} PrintFlow AI</small>
      </footer>
    </div>
  )
}

function TrackJob() {
  const { reference: routeReference } = useParams()
  const [reference, setReference] = useState(routeReference ?? '')
  const [job, setJob] = useState<Record<string, unknown> | null>(null)
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(false)

  const track = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    if (!reference.trim()) return
    setLoading(true)
    setError('')
    setJob(null)
    try {
      const result = await apiRequest<Record<string, unknown>>(`/api/jobs/${encodeURIComponent(reference.trim())}`)
      setJob(result)
    } catch (requestError) {
      setError(messageOf(requestError))
    } finally {
      setLoading(false)
    }
  }

  return (
    <SimplePage>
      <div className="simple-card">
        <span className="simple-icon"><Printer size={21} /></span>
        <span className="eyebrow">JOB STATUS</span>
        <h1>Track your print job</h1>
        <p>Enter the reference you received when you submitted your request.</p>
        <form className="track-form" onSubmit={track}>
          <label className="field"><span>Job reference</span><input value={reference} onChange={(event) => setReference(event.target.value)} placeholder="e.g. PF0123ABCD" required /></label>
          <button className="primary-button full-button" type="submit" disabled={loading}>{loading ? 'Checking…' : 'Check status'} <ArrowRight size={15} /></button>
        </form>
        {error && <p className="form-alert" role="alert">{error}</p>}
        {job && <div className="track-result"><span className="status-dot" /><div><small>JOB STATUS</small><b>{String(job.status)}</b><span>Payment: {String(job.paymentStatus)}</span></div><strong>{formatMoney(Number(job.quotedTotal), String(job.currency))}</strong></div>}
        {job?.completionProvider === 'Mock' && <p className="mock-notice">This was a simulated print. No physical printer was used.</p>}
        <Link className="back-link" to="/">← Back to print portal</Link>
      </div>
    </SimplePage>
  )
}

function AdminPortal() {
  const [token, setToken] = useState('')
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [jobs, setJobs] = useState<AdminJob[]>([])
  const [pricing, setPricing] = useState<PricingConfiguration | null>(null)
  const [pricingMessage, setPricingMessage] = useState('')
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

  const signIn = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    setBusy(true)
    setError('')
    try {
      const result = await apiRequest<{ accessToken: string }>('/api/auth/login', {
        method: 'POST',
        body: JSON.stringify({ email, password }),
      })
      setToken(result.accessToken)
      const auth = { Authorization: `Bearer ${result.accessToken}` }
      const [rows, currentPricing] = await Promise.all([
        apiRequest<AdminJob[]>('/api/admin/jobs', { headers: auth }),
        apiRequest<PricingConfiguration>('/api/admin/pricing', { headers: auth }),
      ])
      setJobs(rows)
      setPricing(currentPricing)
      setPassword('')
    } catch (requestError) {
      setError(messageOf(requestError))
    } finally {
      setBusy(false)
    }
  }

  const savePricing = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    if (!token || !pricing) return
    setError('')
    setPricingMessage('')
    const formData = new FormData(event.currentTarget)
    const readRate = (name: string) => {
      const rawValue = formData.get(name)
      return typeof rawValue === 'string' && rawValue.trim() !== '' ? Number(rawValue) : Number.NaN
    }
    const nextPricing = {
      currency: String(formData.get('currency') ?? '').trim().toUpperCase(),
      blackAndWhitePageRate: readRate('blackAndWhitePageRate'),
      colourPageRate: readRate('colourPageRate'),
      paperSheetRate: readRate('paperSheetRate'),
      a3PaperSurcharge: readRate('a3PaperSurcharge'),
      a5PaperDiscount: readRate('a5PaperDiscount'),
      minimumOrderCharge: readRate('minimumOrderCharge'),
      taxRate: readRate('taxRate'),
    }
    if (Object.values(nextPricing).some((value) => typeof value === 'number' && !Number.isFinite(value))) {
      setError('Enter valid values for every pricing field.')
      return
    }
    try {
      const updated = await apiRequest<PricingConfiguration>('/api/admin/pricing', {
        method: 'PUT',
        headers: { Authorization: `Bearer ${token}` },
        body: JSON.stringify(nextPricing),
      })
      setPricing(updated)
      setPricingMessage(`Pricing version ${updated.version} saved. Existing jobs keep their original quote.`)
    } catch (requestError) {
      setError(messageOf(requestError))
    }
  }

  const updateJob = async (job: AdminJob, action: 'confirm-payment' | 'approve') => {
    if (!token) return
    setError('')
    try {
      const paymentReference = action === 'confirm-payment'
        ? window.prompt('Payment reference?')?.trim()
        : undefined
      if (action === 'confirm-payment' && !paymentReference) return
      await apiRequest(`/api/admin/jobs/${job.id}/${action}`, {
        method: 'POST',
        headers: { Authorization: `Bearer ${token}` },
        ...(paymentReference ? { body: JSON.stringify({ reference: paymentReference }) } : {}),
      })
      const rows = await apiRequest<AdminJob[]>('/api/admin/jobs', { headers: { Authorization: `Bearer ${token}` } })
      setJobs(rows)
    } catch (requestError) {
      setError(messageOf(requestError))
    }
  }

  return (
    <SimplePage>
      <div className={`admin-card ${token ? 'admin-card-wide' : ''}`}>
        <Link className="brand simple-brand" to="/"><span className="brand-mark"><Printer size={17} /></span><span>printflow<span className="brand-ai">.ai</span></span></Link>
        {token ? (
          <>
            <div className="admin-heading"><div><span className="eyebrow">OPERATIONS</span><h1>Print queue</h1></div><button className="text-button" onClick={() => { setToken(''); setJobs([]) }}>Sign out</button></div>
            <p className="admin-subtitle">Review incoming jobs, confirm payments, and approve paid requests for the queue.</p>
            {error && <p className="form-alert" role="alert">{error}</p>}
            {pricing && <details className="pricing-settings">
              <summary><span>Pricing rules</span><small>Current version {pricing.version}</small></summary>
              <form className="pricing-form" onSubmit={savePricing}>
                <label className="field"><span>Currency</span><input name="currency" defaultValue={pricing.currency} maxLength={3} required /></label>
                <label className="field"><span>B/W per page</span><input name="blackAndWhitePageRate" type="number" min={0} max={1000000} step="0.01" defaultValue={pricing.blackAndWhitePageRate} required /></label>
                <label className="field"><span>Colour per page</span><input name="colourPageRate" type="number" min={0} max={1000000} step="0.01" defaultValue={pricing.colourPageRate} required /></label>
                <label className="field"><span>Paper per sheet</span><input name="paperSheetRate" type="number" min={0} max={1000000} step="0.01" defaultValue={pricing.paperSheetRate} required /></label>
                <label className="field"><span>A3 surcharge</span><input name="a3PaperSurcharge" type="number" min={0} max={1000000} step="0.01" defaultValue={pricing.a3PaperSurcharge} required /></label>
                <label className="field"><span>A5 discount</span><input name="a5PaperDiscount" type="number" min={0} max={1000000} step="0.01" defaultValue={pricing.a5PaperDiscount} required /></label>
                <label className="field"><span>Minimum order</span><input name="minimumOrderCharge" type="number" min={0} max={1000000} step="0.01" defaultValue={pricing.minimumOrderCharge} required /></label>
                <label className="field"><span>Tax rate (0–1)</span><input name="taxRate" type="number" min={0} max={1} step="0.01" defaultValue={pricing.taxRate} required /></label>
                <div className="pricing-submit"><button className="primary-button" type="submit">Save pricing <Check size={14} /></button>{pricingMessage && <small role="status">{pricingMessage}</small>}</div>
              </form>
            </details>}
            <div className="admin-table">
              <div className="admin-row admin-table-head"><span>Job</span><span>Customer</span><span>Amount</span><span>Status</span><span>Action</span></div>
              {jobs.length === 0 && <div className="empty-row">No print jobs have been submitted yet.</div>}
              {jobs.map((job) => (
                <div className="admin-row" key={job.id}>
                  <span><b>{job.jobReference}</b><small>{new Date(job.createdAtUtc).toLocaleString()}</small></span>
                  <span>{job.customerName}<small>{job.customerEmail}</small></span>
                  <span>{formatMoney(job.quotedTotal, job.currency)}</span>
                  <span><i className={`job-pill status-${job.status.toLowerCase()}`}>{job.status}</i><small>{job.paymentStatus}</small>{job.completionProvider === 'Mock' && <small>Simulated · not physically printed</small>}</span>
                  <span className="row-actions">
                    {job.paymentStatus === 'Pending' && <button className="small-action" onClick={() => updateJob(job, 'confirm-payment')}>Confirm payment</button>}
                    {job.status === 'AwaitingApproval' && <button className="small-action" onClick={() => updateJob(job, 'approve')}>Approve job</button>}
                    {job.status === 'Queued' && <span className="queue-ready">Ready for queue</span>}
                  </span>
                </div>
              ))}
            </div>
          </>
        ) : (
          <div className="admin-login">
            <span className="simple-icon"><LockKeyhole size={20} /></span>
            <span className="eyebrow">STAFF ACCESS</span>
            <h1>Welcome back.</h1>
            <p>Sign in to manage print requests and payments.</p>
            <form className="track-form" onSubmit={signIn}>
              <label className="field"><span>Email address</span><input type="email" value={email} onChange={(event) => setEmail(event.target.value)} autoComplete="username" required /></label>
              <label className="field"><span>Password</span><input type="password" value={password} onChange={(event) => setPassword(event.target.value)} autoComplete="current-password" required /></label>
              {error && <p className="form-alert" role="alert">{error}</p>}
              <button className="primary-button full-button" disabled={busy}>{busy ? 'Signing in…' : 'Sign in'} <ArrowRight size={15} /></button>
            </form>
            <p className="admin-secure"><ShieldCheck size={13} /> Staff access is protected by role-based permissions.</p>
          </div>
        )}
      </div>
    </SimplePage>
  )
}

function SimplePage({ children }: { children: ReactNode }) {
  return (
    <div className="simple-page">
      <header className="simple-header"><Link className="brand" to="/"><span className="brand-mark"><Printer size={18} /></span><span>printflow<span className="brand-ai">.ai</span></span></Link><Link to="/" className="back-home">Customer portal <ArrowRight size={14} /></Link></header>
      {children}
    </div>
  )
}

function NotFound() {
  return <SimplePage><div className="simple-card"><span className="eyebrow">404 · PAGE NOT FOUND</span><h1>That page went off the printer.</h1><p>Let’s get you back to the print portal.</p><Link className="primary-button full-button" to="/">Return home <ArrowRight size={15} /></Link></div></SimplePage>
}

function formatMoney(value: number, currency: string) {
  return new Intl.NumberFormat('en-TZ', { style: 'currency', currency, maximumFractionDigits: 2 }).format(value)
}

function formatBytes(bytes: number) {
  return bytes >= 1024 * 1024 ? `${(bytes / (1024 * 1024)).toFixed(1)} MB` : `${Math.max(1, Math.round(bytes / 1024))} KB`
}

function messageOf(error: unknown) {
  return error instanceof Error ? error.message : 'Something went wrong. Please try again.'
}

export default App
