# Propozim: rezervimi, pagesa dhe anulimi i njëkohshëm

**Për shqyrtim nga Diari. Nuk është pjesë e degës së integrimit.** Dega `experiment/booking-concurrency` niset nga `integration/ticketbooking-v2` (6280300).

## Problemi

Shërbimi lexon gjendjen, e kontrollon në memorie dhe pastaj ruan. Kur katër kërkesa lexojnë të njëjtën gjendje, të katra kalojnë: i njëjti vend rezervohet katër herë, dhe pagesa ose anulimi i të njëjtit rezervim kryhet katër herë.

## Ndryshimi

| Skedari | Çfarë ndryshon |
| --- | --- |
| `SeatConfiguration`, `BookingConfiguration` | `Seat.State`, `Booking.Status` dhe `Booking.PaymentMethod` janë concurrency token. Skema e databazës nuk ndryshon. |
| `UnitOfWork` | Ruajtja e vjetruar kthehet në `ConflictException`, pra 409 me `{"error": "..."}`. |
| `BookingService.PayAsync` | Ruan `PaymentMethod` para se të thërrasë portën e pagesës. Vetëm një kërkesë e fiton këtë hap, prandaj vetëm një tarifon. |
| `BookingService.CancelAsync` | Ruan anulimin para rimbursimit. Vetëm kërkesa fituese rimburson. |

Të gjitha vendet e një rezervimi ruhen në një transaksion: ose të gjitha, ose asnjë. Portat (`IUnitOfWork`, repositories, gateways) nuk ndryshojnë.

## Sjellja që duhet miratuar

- Një rezervim `Pending` me `PaymentMethod` të plotësuar do të thotë “pagesa është në proces”. `GET` mund ta tregojë për një çast.
- Gjatë kësaj kohe pagesa tjetër dhe anulimi marrin 409: “a payment for this booking is already in progress”.
- Humbësi i garës për një vend merr 409 me tekstin “the data was changed by another request, try again”. Kur vendi është i zënë që në lexim, teksti mbetet “seat N is not available”.
- Pagesa bën dy ruajtje në vend të një.

## Çfarë nuk garantohet

Databaza dhe porta e pagesës janë dy sisteme të ndara, prandaj “saktësisht një herë” nuk mund të premtohet.

| Rasti | Rezultati | Veprimi |
| --- | --- | --- |
| Ndalje ose gabim i panjohur gjatë pagesës | Rezervimi mbetet `Pending` me `PaymentMethod`; nuk tarifohet përsëri, as nuk anulohet | Kontroll me dorë te porta, pastaj korrigjim në databazë |
| Ruajtja dështon pas pagesës | Paratë kthehen dhe rezervimi lirohet për provë tjetër | Nëse edhe rimbursimi ose lirimi dështon, mbetet si rasti më sipër; shkruhet në audit log |
| Ruajtja u krye, por u raportua si gabim | Pagesa mund të kthehet edhe pse rezervimi është `Paid` | Kontroll me dorë |
| Rimbursimi dështon pas anulimit | Rezervimi është `Cancelled`, paratë nuk janë kthyer | Audit log: “Refund failed…”; nuk përsëritet vetë |
| Ndalje mes anulimit dhe rimbursimit | Njësoj, por pa shënim në audit log | Mungesa e “Booking cancelled” për rezervimin |

Rezervimet e mbetura gjenden me:

```sql
SELECT Id, PaymentMethod FROM Bookings WHERE Status = 'Pending' AND PaymentMethod IS NOT NULL;
```

Zgjidhja e plotë kërkon ndryshim kontrate: çelës idempotence te `IPaymentGateway`, gjendje si `RefundPending` dhe një outbox që i përsërit thirrjet. Nuk u zbatua, sepse prek portat e përbashkëta.

## Testet

- `BookingConcurrencyTests`: rendi i kërkesave është i fiksuar; mbulon edhe dështimet, riprovat dhe anulimin e vonuar kur vendi i është dhënë dikujt tjetër.
- `BookingRaceTests`: katër kërkesa HTTP paralele, dhjetë raunde për rast, databazë SQLite e përkohshme. Një portë i mban kërkesat derisa të katra të kenë lexuar të njëjtën gjendje. Shton rreth 35 sekonda.

Testet e reja u ekzekutuan edhe mbi kodin e integrimit, ku dështojnë.

Përgatitur me ndihmën e Claude (AI), nën drejtimin e Rinor Kabashit.
