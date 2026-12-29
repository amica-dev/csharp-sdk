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
    /// Modello contabile.
    /// </summary>
    [DataContract(Name = "ModelloContabile")]
    public partial class ModelloContabile : IValidatableObject
    {
        /// <summary>
        /// Positività o negatività dell&#39;IVA.
        /// </summary>
        /// <value>Positività o negatività dell&#39;IVA.</value>
        [JsonConverter(typeof(StringEnumConverter))]
        public enum SegnoIvaEnum
        {
            /// <summary>
            /// Enum Positivo for value: Positivo
            /// </summary>
            [EnumMember(Value = "Positivo")]
            Positivo = 1,

            /// <summary>
            /// Enum Negativo for value: Negativo
            /// </summary>
            [EnumMember(Value = "Negativo")]
            Negativo = 2
        }


        /// <summary>
        /// Positività o negatività dell&#39;IVA.
        /// </summary>
        /// <value>Positività o negatività dell&#39;IVA.</value>
        [DataMember(Name = "segnoIva", EmitDefaultValue = false)]
        public SegnoIvaEnum? SegnoIva { get; set; }
        /// <summary>
        /// Tipo di operazione contabile.
        /// </summary>
        /// <value>Tipo di operazione contabile.</value>
        [JsonConverter(typeof(StringEnumConverter))]
        public enum TipoOperazioneContabileEnum
        {
            /// <summary>
            /// Enum Apertura for value: Apertura
            /// </summary>
            [EnumMember(Value = "Apertura")]
            Apertura = 1,

            /// <summary>
            /// Enum Chiusura for value: Chiusura
            /// </summary>
            [EnumMember(Value = "Chiusura")]
            Chiusura = 2,

            /// <summary>
            /// Enum Normale for value: Normale
            /// </summary>
            [EnumMember(Value = "Normale")]
            Normale = 3
        }


        /// <summary>
        /// Tipo di operazione contabile.
        /// </summary>
        /// <value>Tipo di operazione contabile.</value>
        [DataMember(Name = "tipoOperazioneContabile", EmitDefaultValue = false)]
        public TipoOperazioneContabileEnum? TipoOperazioneContabile { get; set; }
        /// <summary>
        /// Tipo di registrazione contabile.
        /// </summary>
        /// <value>Tipo di registrazione contabile.</value>
        [JsonConverter(typeof(StringEnumConverter))]
        public enum TipoRegistrazioneContabileEnum
        {
            /// <summary>
            /// Enum Acquisto for value: Acquisto
            /// </summary>
            [EnumMember(Value = "Acquisto")]
            Acquisto = 1,

            /// <summary>
            /// Enum Vendita for value: Vendita
            /// </summary>
            [EnumMember(Value = "Vendita")]
            Vendita = 2,

            /// <summary>
            /// Enum Contabile for value: Contabile
            /// </summary>
            [EnumMember(Value = "Contabile")]
            Contabile = 3
        }


        /// <summary>
        /// Tipo di registrazione contabile.
        /// </summary>
        /// <value>Tipo di registrazione contabile.</value>
        [DataMember(Name = "tipoRegistrazioneContabile", EmitDefaultValue = false)]
        public TipoRegistrazioneContabileEnum? TipoRegistrazioneContabile { get; set; }
        /// <summary>
        /// Effetto sulla partita aperta.
        /// </summary>
        /// <value>Effetto sulla partita aperta.</value>
        [JsonConverter(typeof(StringEnumConverter))]
        public enum AzionePartitaEnum
        {
            /// <summary>
            /// Enum Chiude for value: Chiude
            /// </summary>
            [EnumMember(Value = "Chiude")]
            Chiude = 1,

            /// <summary>
            /// Enum Apre for value: Apre
            /// </summary>
            [EnumMember(Value = "Apre")]
            Apre = 2,

            /// <summary>
            /// Enum Ignora for value: Ignora
            /// </summary>
            [EnumMember(Value = "Ignora")]
            Ignora = 3
        }


        /// <summary>
        /// Effetto sulla partita aperta.
        /// </summary>
        /// <value>Effetto sulla partita aperta.</value>
        [DataMember(Name = "azionePartita", EmitDefaultValue = false)]
        public AzionePartitaEnum? AzionePartita { get; set; }
        /// <summary>
        /// Initializes a new instance of the <see cref="ModelloContabile" /> class.
        /// </summary>
        [JsonConstructorAttribute]
        protected ModelloContabile() { }
        /// <summary>
        /// Initializes a new instance of the <see cref="ModelloContabile" /> class.
        /// </summary>
        /// <param name="id">Identificativo univoco..</param>
        /// <param name="concurrencyToken">Il token di concorrenza implementa il controllo di concorrenza ottimistica: a ogni operazione di aggiornamento o cancellazione il valore del token sul database viene confrontato con quello sull&#39;entità. Se i valori coincidono, l&#39;operazione viene eseguita; se differiscono, si assume che un altro utente abbia effettuato una scrittura nel frattempo e l&#39;aggiornamento viene rifiutato..</param>
        /// <param name="codice">Codice del modello. (required).</param>
        /// <param name="nome">Nome. (required).</param>
        /// <param name="stato">Indica se il modello è attivo o meno..</param>
        /// <param name="registroIvaId">Identificativo univoco di &#x60;RegistroIva&#x60;..</param>
        /// <param name="segnoIva">Positività o negatività dell&#39;IVA..</param>
        /// <param name="tipoOperazioneContabile">Tipo di operazione contabile..</param>
        /// <param name="tipoRegistrazioneContabile">Tipo di registrazione contabile..</param>
        /// <param name="azionePartita">Effetto sulla partita aperta..</param>
        /// <param name="righe">Righe del modello contabile..</param>
        public ModelloContabile(int id = default(int), int concurrencyToken = default(int), string codice = default(string), string nome = default(string), bool stato = default(bool), int? registroIvaId = default(int?), SegnoIvaEnum? segnoIva = default(SegnoIvaEnum?), TipoOperazioneContabileEnum? tipoOperazioneContabile = default(TipoOperazioneContabileEnum?), TipoRegistrazioneContabileEnum? tipoRegistrazioneContabile = default(TipoRegistrazioneContabileEnum?), AzionePartitaEnum? azionePartita = default(AzionePartitaEnum?), List<ModelloContabileRiga> righe = default(List<ModelloContabileRiga>))
        {
            // to ensure "codice" is required (not null)
            if (codice == null)
            {
                throw new ArgumentNullException("codice is a required property for ModelloContabile and cannot be null");
            }
            this.Codice = codice;
            // to ensure "nome" is required (not null)
            if (nome == null)
            {
                throw new ArgumentNullException("nome is a required property for ModelloContabile and cannot be null");
            }
            this.Nome = nome;
            this.Id = id;
            this.ConcurrencyToken = concurrencyToken;
            this.Stato = stato;
            this.RegistroIvaId = registroIvaId;
            this.SegnoIva = segnoIva;
            this.TipoOperazioneContabile = tipoOperazioneContabile;
            this.TipoRegistrazioneContabile = tipoRegistrazioneContabile;
            this.AzionePartita = azionePartita;
            this.Righe = righe;
        }

        /// <summary>
        /// Identificativo univoco.
        /// </summary>
        /// <value>Identificativo univoco.</value>
        /*
        <example>1</example>
        */
        [DataMember(Name = "id", EmitDefaultValue = false)]
        public int Id { get; set; }

        /// <summary>
        /// Il token di concorrenza implementa il controllo di concorrenza ottimistica: a ogni operazione di aggiornamento o cancellazione il valore del token sul database viene confrontato con quello sull&#39;entità. Se i valori coincidono, l&#39;operazione viene eseguita; se differiscono, si assume che un altro utente abbia effettuato una scrittura nel frattempo e l&#39;aggiornamento viene rifiutato.
        /// </summary>
        /// <value>Il token di concorrenza implementa il controllo di concorrenza ottimistica: a ogni operazione di aggiornamento o cancellazione il valore del token sul database viene confrontato con quello sull&#39;entità. Se i valori coincidono, l&#39;operazione viene eseguita; se differiscono, si assume che un altro utente abbia effettuato una scrittura nel frattempo e l&#39;aggiornamento viene rifiutato.</value>
        /*
        <example>12345</example>
        */
        [DataMember(Name = "concurrencyToken", EmitDefaultValue = false)]
        public int ConcurrencyToken { get; set; }

        /// <summary>
        /// Codice del modello.
        /// </summary>
        /// <value>Codice del modello.</value>
        /*
        <example>FATT</example>
        */
        [DataMember(Name = "codice", IsRequired = true, EmitDefaultValue = true)]
        public string Codice { get; set; }

        /// <summary>
        /// Nome.
        /// </summary>
        /// <value>Nome.</value>
        /*
        <example>Fattura di vendita</example>
        */
        [DataMember(Name = "nome", IsRequired = true, EmitDefaultValue = true)]
        public string Nome { get; set; }

        /// <summary>
        /// Indica se il modello è attivo o meno.
        /// </summary>
        /// <value>Indica se il modello è attivo o meno.</value>
        /*
        <example>true</example>
        */
        [DataMember(Name = "stato", EmitDefaultValue = true)]
        public bool Stato { get; set; }

        /// <summary>
        /// Identificativo univoco di &#x60;RegistroIva&#x60;.
        /// </summary>
        /// <value>Identificativo univoco di &#x60;RegistroIva&#x60;.</value>
        /*
        <example>1</example>
        */
        [DataMember(Name = "registroIvaId", EmitDefaultValue = true)]
        public int? RegistroIvaId { get; set; }

        /// <summary>
        /// Righe del modello contabile.
        /// </summary>
        /// <value>Righe del modello contabile.</value>
        [DataMember(Name = "righe", EmitDefaultValue = true)]
        public List<ModelloContabileRiga> Righe { get; set; }

        /// <summary>
        /// Returns the string presentation of the object
        /// </summary>
        /// <returns>String presentation of the object</returns>
        public override string ToString()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("class ModelloContabile {\n");
            sb.Append("  Id: ").Append(Id).Append("\n");
            sb.Append("  ConcurrencyToken: ").Append(ConcurrencyToken).Append("\n");
            sb.Append("  Codice: ").Append(Codice).Append("\n");
            sb.Append("  Nome: ").Append(Nome).Append("\n");
            sb.Append("  Stato: ").Append(Stato).Append("\n");
            sb.Append("  RegistroIvaId: ").Append(RegistroIvaId).Append("\n");
            sb.Append("  SegnoIva: ").Append(SegnoIva).Append("\n");
            sb.Append("  TipoOperazioneContabile: ").Append(TipoOperazioneContabile).Append("\n");
            sb.Append("  TipoRegistrazioneContabile: ").Append(TipoRegistrazioneContabile).Append("\n");
            sb.Append("  AzionePartita: ").Append(AzionePartita).Append("\n");
            sb.Append("  Righe: ").Append(Righe).Append("\n");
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
            // Codice (string) maxLength
            if (this.Codice != null && this.Codice.Length > 10)
            {
                yield return new ValidationResult("Invalid value for Codice, length must be less than 10.", new [] { "Codice" });
            }

            // Codice (string) minLength
            if (this.Codice != null && this.Codice.Length < 0)
            {
                yield return new ValidationResult("Invalid value for Codice, length must be greater than 0.", new [] { "Codice" });
            }

            // Nome (string) maxLength
            if (this.Nome != null && this.Nome.Length > 50)
            {
                yield return new ValidationResult("Invalid value for Nome, length must be less than 50.", new [] { "Nome" });
            }

            // Nome (string) minLength
            if (this.Nome != null && this.Nome.Length < 0)
            {
                yield return new ValidationResult("Invalid value for Nome, length must be greater than 0.", new [] { "Nome" });
            }

            yield break;
        }
    }

}
