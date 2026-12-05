import { motion } from 'framer-motion'
import { ArrowRight, CheckCircle2, ShieldCheck } from 'lucide-react'
import type { JobReceipt } from '../lib/api'

export default function JobConfirmation({
  receipt,
  onTrack,
}: {
  receipt: JobReceipt
  onTrack: () => void
}) {
  return (
    <motion.div className="confirmation" initial={{ opacity: 0, y: 10 }} animate={{ opacity: 1, y: 0 }}>
      <span className="confirmation-icon"><CheckCircle2 size={26} /></span>
      <span className="eyebrow">REQUEST RECEIVED</span>
      <h3>Your print job is in good hands.</h3>
      <p>We’ve received your request. Payment is still pending, and the job will not print until it is paid and approved.</p>
      <div className="reference-card"><small>YOUR JOB REFERENCE</small><b>{receipt.jobReference}</b><span>{formatMoney(receipt.quotedTotal, receipt.currency)} · Awaiting payment</span></div>
      <button className="primary-button full-button" type="button" onClick={onTrack}>Track this job <ArrowRight size={16} /></button>
      <p className="confirmation-note"><ShieldCheck size={14} /> Keep your reference to check job status later.</p>
    </motion.div>
  )
}

function formatMoney(value: number, currency: string) {
  return new Intl.NumberFormat('en-TZ', { style: 'currency', currency, maximumFractionDigits: 2 }).format(value)
}
