/*
 * Amica Cloud API
 *
 * L'Amica Cloud API fornisce accesso programmatico a tutti i dati aziendali gestiti da [Amica 20](https://gestionaleamica.com). Supporta il ciclo completo di documenti, fatture, magazzino, contabilità e anagrafiche. Per guide e documentazione completa, visitare [amica.dev](https://amica.dev/).  ## Autenticazione  Tutte le richieste API richiedono un token OAuth 2.0 Bearer valido, da includere nell'header `Authorization`:  ``` Authorization: Bearer <token> ```  ### Registra la tua app  Per integrare l'Amica Cloud API registra la tua applicazione sull'[**App Store di Amica**](https://apps.amica20.it). Al termine della registrazione ottieni una coppia di credenziali OAuth 2.0 — `client_id` e `client_secret` (il secret è mostrato **una sola volta**) — e scegli gli **scope** e il **flusso di autenticazione** desiderati.  ### Scegli il flusso  La scelta dipende da **come** la tua applicazione si autentica:  - C'è un **utente** che può accedere via browser (web app, SPA, app mobile)? → **Authorization Code con PKCE**. - È un **servizio headless** (backend, batch, integrazione server-to-server) di una **singola azienda**, senza un utente che effettua il login? → **Client Credentials**.  #### Authorization Code con PKCE  Consigliato per le app che operano per conto di un utente Amica ed è l'**unico flusso disponibile per le app pubblicate sul marketplace**. Una sola registrazione serve un numero qualsiasi di aziende: ogni utente autorizza la tua app per la propria azienda tramite la pagina di consenso dell'identity provider, e il token riceve automaticamente il contesto di quell'azienda. La tua app riceve un `code` da scambiare con un access token.  ``` GET  {identity-provider}/connect/authorize?response_type=code&client_id=<client_id>&redirect_uri=<redirect_uri>&scope=openid%20read%20write%20documenti&code_challenge=<challenge>&code_challenge_method=S256 POST {identity-provider}/connect/token      grant_type=authorization_code&code=<code>&code_verifier=<verifier>&client_id=<client_id>&client_secret=<client_secret>&redirect_uri=<redirect_uri> ```  #### Client Credentials  Per integrazioni **server-to-server** senza utente interattivo. Disponibile solo per le **app private**, non per quelle pubblicate sul marketplace. Un'app Client Credentials è **legata a una singola azienda** — quella dell'utente che la registra — e il token ne riceve automaticamente il contesto. Per servire un'azienda diversa serve una registrazione separata; se devi distribuire la stessa app a più aziende usa invece **Authorization Code**.  ``` POST {identity-provider}/connect/token Content-Type: application/x-www-form-urlencoded  grant_type=client_credentials&client_id=<client_id>&client_secret=<client_secret>&scope=comune read write documenti ```  > **Importante:** non includere lo scope `openid` (né `profile`/`email`) in questo flusso. `openid` attiva OpenID Connect — richiede un utente che effettua il login e l'emissione di un ID token — cosa che un flusso server-to-server non prevede: la richiesta viene rifiutata con l'errore `Client cannot request OpenID scopes in client credentials flow`. Indica solo gli scope di risorsa (`comune`, `magazzino`, `documenti`, `contabilita`, ed eventualmente `read`/`write`).  In entrambi i casi la risposta contiene l'`access_token` (JWT con `aud: amica-cloud`) da usare nelle chiamate successive finché non scade (`expires_in`), dopodiché va richiesto un nuovo token. Ogni token contiene uno o più **scope** che determinano le aree accessibili (vedi sotto). Dalla [API Reference](https://amica.dev) è possibile incollare un access token per provare gli endpoint direttamente dal browser.  ## Scope di autorizzazione  L'accesso agli endpoint è governato dagli scope presenti nel token OAuth:  | Scope | Descrizione | |-|-| | `comune` | Anagrafiche: contatti, indirizzi, nazioni, valute, modalità di pagamento, ecc. | | `magazzino` | Magazzino: articoli, listini, movimenti di magazzino, giacenze, distinte base. | | `contabilita` | Contabilità: registrazioni contabili, scadenze, castelletti IVA, fatture elettroniche XML. | | `documenti` | Documenti: fatture, note di credito, DDT, ordini, preventivi, proforma ed emissione. |  Una richiesta verso un endpoint non coperto dallo scope del token riceverà una risposta `403 Forbidden`.  ## Company ID  La maggior parte degli endpoint è relativa a una specifica azienda e segue il pattern:  ``` /api/v3/{companyId}/risorsa ```  Il `companyId` è l'identificativo univoco di ciascun database aziendale. Usare l'endpoint `GET /api/v3/config/Azienda` per ottenere l'elenco delle aziende disponibili.  ## Paginazione  Gli endpoint che restituiscono liste supportano la paginazione tramite query parameter:  | Parametro | Descrizione | |-|-| | `Skip` | Numero di elementi da saltare dall'inizio del set di risultati. | | `Take` | Numero di elementi da includere nella risposta. |  La risposta include due header:  | Header | Descrizione | |-|-| | `X-Read-TotalCount` | Numero totale di elementi che soddisfano il filtro corrente. | | `X-Read-Count` | Numero di elementi effettivamente restituiti nel body della risposta. |  ## Ordinamento e filtri  Gli endpoint lista accettano parametri aggiuntivi:  | Parametro | Descrizione | |-|-| | `Order` | Lista di proprietà per l'ordinamento, separate da virgola. Un segno meno (`-`) prima del nome indica ordine discendente. Es. `-RagioneSociale1,Citta`. | | `Filter` | Condizioni di ricerca: lista di espressioni separate da virgola, ciascuna formata da nome campo, operatore, valore ed eventuale connettore logico. Operatori: `$eq`, `$ne`, `$gt`, `$lt`, `$lte`, `$gte`, `$ct` (contiene), `$nct`, `$sw` (inizia con), `$ew` (finisce con). Connettori: `$and` (default, omissibile) e `$or`; le sotto-query si racchiudono tra `[]`. Es. `RagioneSociale1 $ct acme $or, Fido $gt 1000`. | | `SkipTotalCount` | Se `true`, l'header `X-Read-TotalCount` viene omesso dalla risposta: migliori prestazioni a scapito del conteggio totale. Default `false`. |  ## Espansione oggetti correlati  Gli endpoint singoli e lista supportano il parametro `Expand`. Quando fornito, gli oggetti correlati vengono inclusi inline nella risposta anziché restituiti come riferimenti. È possibile specificare espansioni multiple separate da virgola.  ## Gestione errori  L'API usa codici di stato HTTP standard e restituisce [RFC 7807](https://tools.ietf.org/html/rfc7807) Problem Details in caso di errore:  | Codice | Significato | |-|-| | `400` | Bad Request — validazione fallita o parametro obbligatorio mancante. | | `401` | Unauthorized — token mancante o scaduto. | | `403` | Forbidden — accesso negato (vedi sotto le possibili cause). | | `404` | Not Found — la risorsa richiesta non esiste. | | `409` | Conflict — conflitto di concorrenza. | | `422` | Unprocessable Entity — entità non processabile (es. token di concorrenza obsoleto). |  Un `403` può avere tre cause; nelle ultime due il campo `code` della risposta indica quale:  - il token non possiede lo scope richiesto dall'endpoint; - `code: cloud_not_active` — l'account lavora con una connessione locale e la Cloud API non espone i suoi dati. Per attivare il servizio cloud contatta l'assistenza, poi richiedi un nuovo token: lo stato del servizio è letto al rilascio del token; - `code: company_license_not_active` — la licenza dell'azienda indicata nel percorso è scaduta o non è attiva. Le altre aziende con licenza attiva restano accessibili.  Il motivo dell'errore è sempre nel campo `detail`. Ogni risposta di errore riporta inoltre `overridable`: quando vale `true`, l'errore di validazione è *forzabile* e basta ripetere la stessa richiesta aggiungendo `validationOverride=true` alla query string perché il servizio la accetti. È il caso delle anomalie formali su dati reali — la partita IVA di un fornitore estero, per esempio — che il cliente ha comunque bisogno di registrare.  ## Controllo della concorrenza  Le entità contengono una proprietà `ConcurrencyToken`. Quando si aggiorna un'entità tramite `PUT`, il token nel body della richiesta viene confrontato con il valore memorizzato. Se differiscono, viene restituito un `422 Unprocessable Entity`. Usare sempre l'ultimo token ricevuto da una risposta `GET` o `POST`. 
 *
 * The version of the OpenAPI document: 3.3.10
 * Contact: assistenza@gestionaleamica.com
 * Generated by: https://github.com/openapitools/openapi-generator.git
 */


using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.IO;
using System.Runtime.Serialization;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;
using System.ComponentModel.DataAnnotations;
using OpenAPIDateConverter = Amica.Sdk.Client.OpenAPIDateConverter;

namespace Amica.Sdk.Model
{
    /// <summary>
    /// Utilizzato dal metodo &#x60;Compute&#x60; di &#x60;DocumentoService&#x60;.
    /// </summary>
    [DataContract(Name = "DocumentoComputeData")]
    public partial class DocumentoComputeData : IValidatableObject
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="DocumentoComputeData" /> class.
        /// </summary>
        /// <param name="ivaEsclusa">Indica se i prezzi del documento sono IVA esclusa. Con IVA inclusa l&#39;imposta di ogni riepilogo si ricava dall&#39;importo ivato delle righe (&#x60;ImportoIvato&#x60;), come nel client Windows. Se non indicato vale &#x60;true&#x60;..</param>
        /// <param name="righe">Metadati delle righe del documento..</param>
        /// <param name="speseDocumento">Metadati dell&#39;elenco delle spese..</param>
        /// <param name="scontoPercentuale">Sconto, in percentuale, da calcolare sull&#39;intero importo del documento. Il valore è una frazione: &#x60;0.05&#x60; corrisponde al 5%..</param>
        /// <param name="scontoPagamentoPercentuale">Sconto riconosciuto in base alla modalità di pagamento utilizzata (es.: +5% in caso di rimessa diretta). Il valore è una frazione: &#x60;0.05&#x60; corrisponde al 5%..</param>
        /// <param name="scontoIncondizionatoImporto">Sconto, in valuta, da applicare all&#39;intero importo del documento..</param>
        /// <param name="cassaPrevidenzialePercentuale">Contributo cassa previdenziale (percentuale) da applicare al documento. Il valore è una frazione: &#x60;0.04&#x60; corrisponde al 4%..</param>
        /// <param name="cassaPrevidenzialeCausaleIvaId">Identificativo univoco della causale IVA della cassa previdenziale..</param>
        /// <param name="ritenutaIncludeCassaPrevidenziale">Indica se la ritenuta debba essere applicata all&#39;importo della cassa previdenziale riportato nel documento..</param>
        /// <param name="quotaRitenutaSuImponibile">Quota dell&#39;imponibile su cui applicare la ritenuta. Il valore è una frazione: &#x60;1.00&#x60; corrisponde al 100%..</param>
        /// <param name="ritenutaPercentuale">Quota di ritenuta da applicare al documento. Il valore è una frazione: &#x60;0.20&#x60; corrisponde al 20%..</param>
        /// <param name="enasarcoImporto">Importo Enasarco..</param>
        /// <param name="abbuonoImporto">Importo dell&#39;abbuono..</param>
        /// <param name="bonusFiscalePercentuale">Importo del bonus fiscale. Il valore è una frazione: &#x60;0.05&#x60; corrisponde al 5%..</param>
        public DocumentoComputeData(bool ivaEsclusa = default(bool), List<DocumentoComputeDataBeneServizio> righe = default(List<DocumentoComputeDataBeneServizio>), List<DocumentoComputeDataSpesa> speseDocumento = default(List<DocumentoComputeDataSpesa>), double scontoPercentuale = default(double), double scontoPagamentoPercentuale = default(double), double scontoIncondizionatoImporto = default(double), double cassaPrevidenzialePercentuale = default(double), int? cassaPrevidenzialeCausaleIvaId = default(int?), bool ritenutaIncludeCassaPrevidenziale = default(bool), double quotaRitenutaSuImponibile = default(double), double ritenutaPercentuale = default(double), double enasarcoImporto = default(double), double abbuonoImporto = default(double), double bonusFiscalePercentuale = default(double))
        {
            this.IvaEsclusa = ivaEsclusa;
            this.Righe = righe;
            this.SpeseDocumento = speseDocumento;
            this.ScontoPercentuale = scontoPercentuale;
            this.ScontoPagamentoPercentuale = scontoPagamentoPercentuale;
            this.ScontoIncondizionatoImporto = scontoIncondizionatoImporto;
            this.CassaPrevidenzialePercentuale = cassaPrevidenzialePercentuale;
            this.CassaPrevidenzialeCausaleIvaId = cassaPrevidenzialeCausaleIvaId;
            this.RitenutaIncludeCassaPrevidenziale = ritenutaIncludeCassaPrevidenziale;
            this.QuotaRitenutaSuImponibile = quotaRitenutaSuImponibile;
            this.RitenutaPercentuale = ritenutaPercentuale;
            this.EnasarcoImporto = enasarcoImporto;
            this.AbbuonoImporto = abbuonoImporto;
            this.BonusFiscalePercentuale = bonusFiscalePercentuale;
        }

        /// <summary>
        /// Indica se i prezzi del documento sono IVA esclusa. Con IVA inclusa l&#39;imposta di ogni riepilogo si ricava dall&#39;importo ivato delle righe (&#x60;ImportoIvato&#x60;), come nel client Windows. Se non indicato vale &#x60;true&#x60;.
        /// </summary>
        /// <value>Indica se i prezzi del documento sono IVA esclusa. Con IVA inclusa l&#39;imposta di ogni riepilogo si ricava dall&#39;importo ivato delle righe (&#x60;ImportoIvato&#x60;), come nel client Windows. Se non indicato vale &#x60;true&#x60;.</value>
        /*
        <example>true</example>
        */
        [DataMember(Name = "ivaEsclusa", EmitDefaultValue = true)]
        public bool IvaEsclusa { get; set; }

        /// <summary>
        /// Metadati delle righe del documento.
        /// </summary>
        /// <value>Metadati delle righe del documento.</value>
        [DataMember(Name = "righe", EmitDefaultValue = true)]
        public List<DocumentoComputeDataBeneServizio> Righe { get; set; }

        /// <summary>
        /// Metadati dell&#39;elenco delle spese.
        /// </summary>
        /// <value>Metadati dell&#39;elenco delle spese.</value>
        [DataMember(Name = "speseDocumento", EmitDefaultValue = true)]
        public List<DocumentoComputeDataSpesa> SpeseDocumento { get; set; }

        /// <summary>
        /// Sconto, in percentuale, da calcolare sull&#39;intero importo del documento. Il valore è una frazione: &#x60;0.05&#x60; corrisponde al 5%.
        /// </summary>
        /// <value>Sconto, in percentuale, da calcolare sull&#39;intero importo del documento. Il valore è una frazione: &#x60;0.05&#x60; corrisponde al 5%.</value>
        /*
        <example>0.05</example>
        */
        [DataMember(Name = "scontoPercentuale", EmitDefaultValue = false)]
        public double ScontoPercentuale { get; set; }

        /// <summary>
        /// Sconto riconosciuto in base alla modalità di pagamento utilizzata (es.: +5% in caso di rimessa diretta). Il valore è una frazione: &#x60;0.05&#x60; corrisponde al 5%.
        /// </summary>
        /// <value>Sconto riconosciuto in base alla modalità di pagamento utilizzata (es.: +5% in caso di rimessa diretta). Il valore è una frazione: &#x60;0.05&#x60; corrisponde al 5%.</value>
        /*
        <example>0.05</example>
        */
        [DataMember(Name = "scontoPagamentoPercentuale", EmitDefaultValue = false)]
        public double ScontoPagamentoPercentuale { get; set; }

        /// <summary>
        /// Sconto, in valuta, da applicare all&#39;intero importo del documento.
        /// </summary>
        /// <value>Sconto, in valuta, da applicare all&#39;intero importo del documento.</value>
        /*
        <example>10.0</example>
        */
        [DataMember(Name = "scontoIncondizionatoImporto", EmitDefaultValue = false)]
        public double ScontoIncondizionatoImporto { get; set; }

        /// <summary>
        /// Contributo cassa previdenziale (percentuale) da applicare al documento. Il valore è una frazione: &#x60;0.04&#x60; corrisponde al 4%.
        /// </summary>
        /// <value>Contributo cassa previdenziale (percentuale) da applicare al documento. Il valore è una frazione: &#x60;0.04&#x60; corrisponde al 4%.</value>
        /*
        <example>0.04</example>
        */
        [DataMember(Name = "cassaPrevidenzialePercentuale", EmitDefaultValue = false)]
        public double CassaPrevidenzialePercentuale { get; set; }

        /// <summary>
        /// Identificativo univoco della causale IVA della cassa previdenziale.
        /// </summary>
        /// <value>Identificativo univoco della causale IVA della cassa previdenziale.</value>
        /*
        <example>1</example>
        */
        [DataMember(Name = "cassaPrevidenzialeCausaleIvaId", EmitDefaultValue = true)]
        public int? CassaPrevidenzialeCausaleIvaId { get; set; }

        /// <summary>
        /// Indica se la ritenuta debba essere applicata all&#39;importo della cassa previdenziale riportato nel documento.
        /// </summary>
        /// <value>Indica se la ritenuta debba essere applicata all&#39;importo della cassa previdenziale riportato nel documento.</value>
        /*
        <example>false</example>
        */
        [DataMember(Name = "ritenutaIncludeCassaPrevidenziale", EmitDefaultValue = true)]
        public bool RitenutaIncludeCassaPrevidenziale { get; set; }

        /// <summary>
        /// Quota dell&#39;imponibile su cui applicare la ritenuta. Il valore è una frazione: &#x60;1.00&#x60; corrisponde al 100%.
        /// </summary>
        /// <value>Quota dell&#39;imponibile su cui applicare la ritenuta. Il valore è una frazione: &#x60;1.00&#x60; corrisponde al 100%.</value>
        /*
        <example>1.0</example>
        */
        [DataMember(Name = "quotaRitenutaSuImponibile", EmitDefaultValue = false)]
        public double QuotaRitenutaSuImponibile { get; set; }

        /// <summary>
        /// Quota di ritenuta da applicare al documento. Il valore è una frazione: &#x60;0.20&#x60; corrisponde al 20%.
        /// </summary>
        /// <value>Quota di ritenuta da applicare al documento. Il valore è una frazione: &#x60;0.20&#x60; corrisponde al 20%.</value>
        /*
        <example>0.2</example>
        */
        [DataMember(Name = "ritenutaPercentuale", EmitDefaultValue = false)]
        public double RitenutaPercentuale { get; set; }

        /// <summary>
        /// Importo Enasarco.
        /// </summary>
        /// <value>Importo Enasarco.</value>
        /*
        <example>0.0</example>
        */
        [DataMember(Name = "enasarcoImporto", EmitDefaultValue = false)]
        public double EnasarcoImporto { get; set; }

        /// <summary>
        /// Importo dell&#39;abbuono.
        /// </summary>
        /// <value>Importo dell&#39;abbuono.</value>
        /*
        <example>0.0</example>
        */
        [DataMember(Name = "abbuonoImporto", EmitDefaultValue = false)]
        public double AbbuonoImporto { get; set; }

        /// <summary>
        /// Importo del bonus fiscale. Il valore è una frazione: &#x60;0.05&#x60; corrisponde al 5%.
        /// </summary>
        /// <value>Importo del bonus fiscale. Il valore è una frazione: &#x60;0.05&#x60; corrisponde al 5%.</value>
        /*
        <example>0.0</example>
        */
        [DataMember(Name = "bonusFiscalePercentuale", EmitDefaultValue = false)]
        public double BonusFiscalePercentuale { get; set; }

        /// <summary>
        /// Returns the string presentation of the object
        /// </summary>
        /// <returns>String presentation of the object</returns>
        public override string ToString()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("class DocumentoComputeData {\n");
            sb.Append("  IvaEsclusa: ").Append(IvaEsclusa).Append("\n");
            sb.Append("  Righe: ").Append(Righe).Append("\n");
            sb.Append("  SpeseDocumento: ").Append(SpeseDocumento).Append("\n");
            sb.Append("  ScontoPercentuale: ").Append(ScontoPercentuale).Append("\n");
            sb.Append("  ScontoPagamentoPercentuale: ").Append(ScontoPagamentoPercentuale).Append("\n");
            sb.Append("  ScontoIncondizionatoImporto: ").Append(ScontoIncondizionatoImporto).Append("\n");
            sb.Append("  CassaPrevidenzialePercentuale: ").Append(CassaPrevidenzialePercentuale).Append("\n");
            sb.Append("  CassaPrevidenzialeCausaleIvaId: ").Append(CassaPrevidenzialeCausaleIvaId).Append("\n");
            sb.Append("  RitenutaIncludeCassaPrevidenziale: ").Append(RitenutaIncludeCassaPrevidenziale).Append("\n");
            sb.Append("  QuotaRitenutaSuImponibile: ").Append(QuotaRitenutaSuImponibile).Append("\n");
            sb.Append("  RitenutaPercentuale: ").Append(RitenutaPercentuale).Append("\n");
            sb.Append("  EnasarcoImporto: ").Append(EnasarcoImporto).Append("\n");
            sb.Append("  AbbuonoImporto: ").Append(AbbuonoImporto).Append("\n");
            sb.Append("  BonusFiscalePercentuale: ").Append(BonusFiscalePercentuale).Append("\n");
            sb.Append("}\n");
            return sb.ToString();
        }

        /// <summary>
        /// Returns the JSON string presentation of the object
        /// </summary>
        /// <returns>JSON string presentation of the object</returns>
        public virtual string ToJson()
        {
            return Newtonsoft.Json.JsonConvert.SerializeObject(this, Newtonsoft.Json.Formatting.Indented);
        }

        /// <summary>
        /// To validate all properties of the instance
        /// </summary>
        /// <param name="validationContext">Validation context</param>
        /// <returns>Validation Result</returns>
        IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
        {
            yield break;
        }
    }

}
