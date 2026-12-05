const apiBaseUrl = (import.meta.env.VITE_API_BASE_URL as string | undefined) ?? 'https://localhost:7157'

export type DocumentUpload = {
  id: string
  originalFileName: string
  contentType: string
  sizeBytes: number
  detectedPageCount: number | null
  processingStatus: string
  pageCountNotice: string
}

export type PriceQuote = {
  breakdown: {
    printedPagesCharge: number
    paperCharge: number
    subtotal: number
    tax: number
    total: number
    currency: string
    pricingVersion: number
  }
  physicalSheets: number
}

export type JobReceipt = {
  id: string
  jobReference: string
  status: string
  paymentStatus: string
  quotedTotal: number
  currency: string
  createdAtUtc: string
}

export type AdminJob = {
  id: string
  jobReference: string
  customerName: string
  customerEmail: string
  status: string
  paymentStatus: string
  quotedTotal: number
  currency: string
  createdAtUtc: string
  completionProvider: string | null
}

export type PricingConfiguration = {
  id: number
  version: number
  currency: string
  blackAndWhitePageRate: number
  colourPageRate: number
  paperSheetRate: number
  a3PaperSurcharge: number
  a5PaperDiscount: number
  minimumOrderCharge: number
  taxRate: number
  updatedAtUtc: string
}

type RequestOptions = Omit<RequestInit, 'headers'> & {
  headers?: Record<string, string>
}

export async function apiRequest<T>(path: string, options: RequestOptions = {}): Promise<T> {
  const headers = new Headers(options.headers)
  if (options.body && !(options.body instanceof FormData)) {
    headers.set('Content-Type', 'application/json')
  }

  let response: Response
  try {
    response = await fetch(`${apiBaseUrl}${path}`, { ...options, headers })
  } catch {
    throw new Error('Can’t reach the PrintFlow service. Check that the API is running and try again.')
  }

  if (!response.ok) {
    const problem = await response.json().catch(() => null) as
      | { title?: string; detail?: string; errors?: Record<string, string[]> }
      | null
    const validationMessages = problem?.errors ? Object.values(problem.errors).flat() : []
    throw new Error(validationMessages[0] ?? problem?.detail ?? problem?.title ?? `Request failed (${response.status}).`)
  }

  if (response.status === 204) return undefined as T
  return await response.json() as T
}
