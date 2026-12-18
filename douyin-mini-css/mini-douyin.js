(() => {
  const MAX_MINI_WIDTH = 580;
  const STORAGE_KEY = 'dy_mini_ui_profiles_v2';

  const XIAOFEIYU_ICON_URL = 'data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAEAAAABACAYAAACqaXHeAAAAAXNSR0IArs4c6QAAAARnQU1BAACxjwv8YQUAAAAJcEhZcwAADsMAAA7DAcdvqGQAACLESURBVHhezZt3kFzXdeaxVbt/uXbLu2WXt3Zd69pdy1K5XOJWybaCrbCiSa5IWRLFJGYiEBRJMIgBCpRNi5QoUoygCFBEIEEABBGIOMDMABhgMJjYEzrNdM9MT+ecu997ndNv69w3gzCMlrRVe6pu9czr9M53T/jOuadXrPgI4RNKh87yS/9fyXK9PlLkDUMjkxw6cmrx7cuVk/+XX/vtpdVuUywWicVihIJBstkMnc7v8vkf9V7z3pfrfF6WXpbPF9j0xjuXvvdj5aO++P3SaDSJRMIsLMwTCniJhYLMud1YRi0MDw0Tj8eXv0XJ78valuv+PnN/Y8u7lMuV5Zd/L5LL5Qj4veTSceg0qJaKzLmmmZ+bJR6LEYvGcNgdaJq2/K3/aqBNwD74PR+qvMj2HQeIx1PLL//OEggE8M7P0m6Y4KbiYWzWCTStuPyltFrN5Zd+C/lg5Zfk/QAsvv7tnQeIRhOXPPVJ5KP8N5FI4LBOQKepVjYVx2G30m63l7/0I+WjvkPkkz1vvub9ACzKlm170DR9+eWPFfnwD7oBuWa3WqnqRdr1CvWKgXVynEbz0l3+oPdeLB/2+Uvycc+bsvR8hw9UvljU+M3m3csv/05SrVZx2KwgCjfquJ1W4okPDnT/T2UZNh8IwLlBC0e7ltLg70fEzCctY7SqFZqVMoMDZwkFQ8zPe5iensHhcOByu1lYWMDvDxCNRil+QFz43eVSBN4HQLPZ5LVNOygUf79fLrl+146dCgTabfbsfofDBw9z7GgX/adPMzYyjMNmw2m3MTkxzuC5c5zo6aX7eDfHjx3DYrGQzeWWf+xvIcsAiEXjHDjQw+jolPKd491nFBH6cPk4/7ogmUxG5fRTJ08xOjKCzWaj+3gXzslxXE6H+SIJgBLtG3VKBZ1GpQKdFq1ahUa5Si6VxTHl4PDBLt7YtIXNm7fQ39//e7OOFa9t3EEkkuDQ4V6s1mmCwfCyl3xyhZdEcvnRrqPs37uPaaeDWrWsPqfdrGPk80xPTRINBqgZOs1SibpeJBEKkUnEMQo5kpEYEV+IdDRBOZunVtRplMqUi0VmZ9wcPniIN7e9SdfRLpLJ5PKv/8QiG75iKQqHw1He2PwuC97g8td9YjEMg5GREU6ePEkw4FfXGmWDbCJJo6zTKGvUi0Xa5TJNQ6NaKFBMpskm4hQyKapGkZpeoJTJUkxlSEfjGLksdU2joZnvlb8lhpSKRaYdDuVWx7qOKdf9beSSGODx+HnnncMXX3qffFiakeB1tv8skVDIvNBqMOOY59D+s+x9p4++3jEKqTRNUaYoChVoGRo1vUhVlC7mMTIZtHSKmlGkoReUZVS0IlWtSE2UL8gq0CiaIJXk/0qVwYEB3ty6jXB4ufV+vCgAfL4g8x4fY6OTxBbJzwcpKbL8eqvVwuVyMT09TWeRuaUjCQb6LIwM2vHOhYgE4wTmA+TiaZq6rkCoFArYJ1xMjDhJx1M0KiUFjJHOEg9HlLmLRVSLBepF2X2NWqFIrVCgXhC3KFDWNPKpFJ16nVQ8zttvbWdqynrJ/X2QXKzDitExK7lcgYMHe4nF/3X+JGYXDAZJpxcpc7NO2BfAcm6SRChGs2bQaZRplg2qhbwyY1FCTLlcKOBfCDHQN8mRAwOkoglauqFA0DN5Qr4g5cX3yM4r5fMFqvkClWJeraqmUS0W0dJpmuUyjUqZd3bsYHh4ePmtfqisOHSol/37u/H6ghw/3kc08snIia7rZDNp6jWJ2m069RrJSISgx0ujotOoatRKYto58skEpWzu/A4urXbZoFHSmRydxjJoo6np6npT18gn0wTks3Rd7bZcl5hRKeYoa3m1xDpkiXvIZ8tr27Ua+/fuZWpq6pL7XW65S6JcoFQqq8qr3W6SzqSXv+Z9Eo6E8fu9tJp15evtapVcPEE2GaNZNaiWi1TLBUpallw8rszdNOFF5RcVUsouusPQaYtyHXERUaapGyTDURKRiAKpqhWoGDkqpRxl3QTAXDkq4hIFiRUF9FxWZZv9+/aquPRx8j4i9HEyOzvLrNsFrTrtepVKycAo5Cmkk9TKGtVSgYosLU8+HqeaE58VZcVvF5e64SUQirSNEoH5IM6pGVql0qKlFKlpGtFQUKXOqlGgLMqX8osAmJZQ0WUV1JKyWstlKMt3lEvs3fMuhcIH84WCVuLsyMwnB0Co7IzLRdDvU+beqpRVhK7oOkY+R12UVjuUp1YqUkylqGRyi/57keJ5WQXzUf2/CIRWZGrMRimXVzFiCQA9n0PLppVyFUO+o3CRBeSoiGWI8vKcLkBpFFIpWtUqYb+Po0ePLleFQtGgq9dCJJb5ZABIsJuZniaTTJFJpWjWa1QkSheLGLmcCkjlYpZ6SVMpzMhn0FMpFdDOK7ik7IesdrmExz1PNBCiYehUFn27qmtUtBy10uJuG4s7vugCcq2mFVSqlOuSVsu5PFoyJf02zvX3456dvUSfBW8Uf8DMdh8LQLPVYsbpJBYIcuTgYdXQaNXrSvlSTnYnQy6ZoFWv0SiXKWtF8snYBeUWc/dyhS9Ziz4vxGfeNavYoQBQFWWNPFWJAbLDWhYtl1IWJtxBQDDBEJ5gEiUVDCWTpFImKJrGsa4uGo3GokYdiYjqL5vT+34ALiY68uj3+/F7PBw/coze472Ku0sKEwAkJaUjEUr5vOLzAkIxm0HPZlRKE+VE+Y8HQF6jUckXcdmnF3ddTD2nFG02apRld0tF9GyKqjJ10/TVrmuSWs10KUvxiWwWLZNRQdo6Po7NZr9Ez3a7RTSafj8AF4swK7fbjc/nY9wyrnZFcrNCXNcVGyvEE9R1nU6zTqfVIJ9JK6oqlFUAUgAsU3a58ubfRVpGiRnrNPl0yvRrYYMVQ3WPSlqRsoCi5dBzaeVqSnlhiItE6eIlLiqWKfdZLhbo7elRpO2CmJu8Ynh4lLGxcQzduOhJFLkZHR0lHAqrMjQejap0VFJpzPySfCqpLKEmnaNWg2rZUBYg1lArG5Qlei/bbcnlS0rLc+dXQQAw8Lo9pCIRVQ122g2qlZL6W8/lKGZT1CuaCoqyCeJuS/dy8ZJrEgzzmRSlQl5VmlPjE6r/sFxWXHvtXVx++XW8/PKm8xebrSYjI6OK4oobhEMhKoahTL+uFWloOkY2QyGXVruvipVyCV1SkF5U5Wy7UaNeMqgLuRE2t7hE+UpOsoKYuUZFl5vVlUJ1XSMWipCKxsRI1b3UKhIPiiobpKMRVVDp+axyuwu+f4EqXwBAVylR3EDuLRWLYbO+nyavWLn6Ea6/8R5+9JOnzl8UAiEmL6lPGF8mlV6knQVVxAgIWiqlTEtdlx3UNLLJOLWSaQ3iEkKNhadL2mzWqupGKtmcKnwajQrtdoN2q069UqKmmwBl4glymQzFXI5oMKisTnhG1TCI+INU8ln1f92Q72kqE18CQFmXskgze8iGFcSdpIIsl5iwjFOv1y8F4OZb7+O716/hscf/SV2o1aoMDAxQLksND7ls1typRTYnN6mifyZjXl8EoyFRPB5VRY1SvGEumg1lgnJdYkNBaLFWpFWvKitp1iqmFS1G8UI6jVbIMzJk4cC7h8jFY9Bu0qxWiEfi6jsLmQRnTp5mcmxCTISWAKhigSguscG8L9mUfDKp3ItaFZfDQUw+72IA1qx9jDtWPsj969bTbrVV1Pd4POrJeqNBLpNVwU/V4otIa+kMFQlwmqYaGGKaLb1EKhxWTQ616406rVr1vIvIDcrnLMy6TbdYMtUl1ieZJS9BTlcKv/bKm5zs7ef5X27i3Z0HlelbJyZ56eWtrP7+03z9qsf44lfu5+fPbKRRK9GulM3PkJ3XNRUzxDqK6bS613apTMTnZ2527lIA7rnnce5c9SC33XE/xaLB1ISNXDavnhTzT8YTKtcrH170Mz2VplHQoFbHPjWBR0rhcplUOEJlMQ2J36sAqVKTRqdSwTU1xe4dOyTILKasxUpvMRtIHZCNJ/nF0xvY8PJWqtUyU+NW+k70c/C9Lr55/eP8wz8+yQOPbWfL9j6ee/kwX7lyPY8+/iz1sq7MXCxErCCfFAstUsxkFDGSzxYwbMvK5RWr7vkRq1Y9xvduvodgIMbo8LgqjkSi0RjhQFD5vCIYmpn69ExGFTTC2La/volkMERL10mEwipgmUotNjBUji6qdviRt3bw1ksb5GDwfOpTu7+YIYQ7RLx+TvX0c7Z/mB8+/gt+s/FtCcus/v7Pue7OV9n29mlOnJxgw6/3MzRsZ/+BYa659gn++clXVNyRjCQpUqpJoeh6NoueztA0DBWULaNjl6TDFbff/UPWrPoRN950Ny7XHMODExhGSb3IYbMrXi2Ky+4rthaJomWztCoVAnYrvZu3KtQbukY6FlFoL0XjJeWlpq9oOme2vsm5Xe9Q1w2qizXBeQtQVmAGsGImyYYXNxMJBrFbHcy6Zrjym4+wYVMPe/eeYdOmw7y77yRvv9PDa68fZfuO01x5zeN0Hzuh3KduaOSSKdUskUIqLxZrGKp4m5qYVK278wDcdvs6brvzAW68aS0TkzbO9I2QzeTRdI2hwSFV9Chl1G5qxAIh5c/ywY6e48x0HaWczylryKcSGOmMSYAuAkDcI+b34Tq4D0fXIbRszkyFigFeAEA1O/IFcomEii31snk4eq5/iL/96jpe39LNrzcdYPuuHn761Ju8sGEfb27vZnh4miuuXs+m13cogiO+X0hnVC9S7lMeZffbEgid0+SyF9rrK1bd/Rh337Oea69bzemzQ0w755ibXWB2bg6XzU6rvAiAKnwK+Of8Kqr77Q6sx48QdDtUk8JsZ2XUEuWWmpiiVKdSZWagn6xzHN/YMImAj3IuZ3L3i5QX95LHYjpFvWwoHxbz37Z5F3/1+e+z5e0TdHUP8dbObn76L2/yqxd384tf7eKdd/v4h6sf4cjhbsVBJMgKb8ilkuj5PKl4QlkA1Sqz9hni8QtnnivWfv+HyPrWd+6i6/hJlQZ7j59mbHBM+bMiP2L+UpqmsnhdfqpljbmRITKBeUbODZhESIhNPk8xlaSUzaqgI3lZurqSy50ne2hnI2RmHfhsVpPEXLz7hSIlSa25HFmh14aheIfQ4N279vE/L7uFl147wptvd/PiK3vZ/vZxXt24nxc37OP1zce4+lsP47DaoFFVAdgo5ilk0+TTWWLhKE2jBNUa9gkbgcAFRrhi1ZpHWX33Y1x7/Wp27tqnLtpt0wQXgvjmFkhGYzQUo9PIxxMEvRGi3gXCDjk8qWAZGGBuZk7laYn6mURMZQ0JRFI3CIBGOoXPMgzlDPVUkLnx0cUUuOj3AoBwgFQSLZMlHUuqtphcFyCNQpFb73ycr1z+kHKDru5hXt14gN9sOcrgsIO16zZwxVWrKRdzNMtmipVsJOCnI0migQitkmkB4yOT+HyBiwF4BHGD795wN6/+equ6KGMq8UiEQ3uOkUmkVI0tUT8dieOyLZAMBWgWM0CZdGAOp92B026nU5eTnJTpc3pRBcVMOkk2HCQ77wAjCUaaiMelApTEALNnYLa9s/LeTIZUJKYUX6ruqNXIpDLcdPNDfOazd/HAI1vZtPkYTz27h69duZ7PXHYLm994V1mLouoqXcvn5ol4QmaDtmKeJwycsRDwXzj7UFR41ZrHuOGme3jml6+qi4GAn3g4xJ6dB0lG06qgkJVNpOg72s9rzz7L7Tdcx9Hd22kYWZxjoxw78B506ip4Rf0BqFawjY0yO+Mg4ZunmgxCTYNqkVouSSwQMIOgSoUm0ZL2eCqWIB2OqZR4nuMXNWjW8M76uPHGB/jMZ2/mc19czd9/bQ133Plj9uw+TsWoqLghr1dZS7lUFo99gXwqQ6OiUSpo9Bw7hxwHXgTAo4gb3HTLffzzk8+ri55Zt/KhsVErtolZtExOmXMukePksbN8/TN/yZ/9hz/kj//gP7L+gR8wfLKH04cOUa8a1IwC+USSSlFj4uQpPOPjeF0zzNttLLhc+OZniQZ82EZGCLjcpANBFTRbhk46miLsDZGLSnP0AgCq+VKUjdCUC254aSvvbD+MY2oWj9uvmrJSZyxVh7IEBDH96Sm3OmNoVnRSkRRdh/rJXpIF1pgA3Hr7Azy6/ikqkt/9PsplgxnnPCMDdpKhhIrqerrAjjf38YNbb2O8u4+Vt67h3674Q9beegfByXFSPp9KXdIZll79eHc30VkX6aCfQshHKuAlHfajJcIkPdN4rFbKBTOFCgCJQJRZ+5xZWywyT1lSh0jbrZBMUyloRLwxEsEM9YpOyC/s0yzGhAKbBZGmynEBZ3ZmgWbJULFhwR2i59jgpTxgCYA77nqYe+9fr2p/34KHZDJOPJZkeMCO1xWimi+SjaU5+l4PW154iU4xx/rHn+YvPn09//j167GdPE7E5SQeCtCulShmEizYrSSCPsL2CYzQPFQKKgagxUFPEJ53E4+EVaptl3RC7gATQzYVzC6uParSKC1oZKJJSnlJxUG87pDqCgkYorTQXymBxewlG8khiX8uQNgfoV2rKOAmLfOc7B2mXq9dAGDlIgB3rfoBEhBjsThOp4N8PketVmP43BRum59MLE08FGF8cIqju/bIoRg/e3ojf37Z/XzjmgfpPXiImpZienyUTMSvWljpkJf0nBO/fYqhE0c5few9gtNj0BATrNAxcjgnpjAyWagYzFrnmRpx0pDm6mJckCwhJbREdanpi/kc8y4//rmwKr1jgZjZQBXzN3SKyZSi6s1KSdFhKYoEgHQszfC5aY4ePkWrtdQfhBWi+EpZq3/ArXesIxAM45x2qoEGEeukE8e4m+B8UB1UnOo6y1D3CWjqHHjvBKufOM5/+9wDHDl0UmUFLTRPPrxAJhagEPHSyMXpeftNrvyLT/Ff/v0f8IXLLuNnP/kJvUcPU0zHKCZiWAcnFFucHLEx65xTHWKzbW4CIBYgDZB0PKk60y6Hh4AnrFpiyWiU6lKwlIInmyEZiysGa6bXgor+c64AI4MzHDnUe8n02Yo7Vz7EXSsfZuWaR7jxe2tZWPCric1EwjwnTMSTjA5O4HP5Cc36Geob48TBQzRj84S8Pt7o8fLMTisuxyxUMqAl1Wrmo1QzETp6mqjbyfS5QR677yH+9D//FX/56b/jT/7oU3z2L/+Ka674GpuefwG/a4GJYQcpyQAlqT1MGi27LxFdqrp8OsOCy4Nzco6gxzxAzcSTi5WqeYosBCuw4KNZqajALe4hwXPCMo9ldI6xkUnq0qe4AMDD3LnqYczO0BrGx62qhTw3N3++app2ujhx9AyuSTcT52wc2ryZZsSNPj/NmMVFMK6p1EYxTqeQgHwc5LGYNP8umVF3/frn+LNP3cLnvrCO+9c9yWWXfVXG1Pijf/dv+PE9axnpH1WDEA2pIcT0czl1ZC69Qilvhdf39w0yNeoi4A4rxbLJtNlvkDJYGGlFxzPtwciZYJTyOVLK/GcYH5llfs5LqVS6AIC4wF2rf2CSoevX0NN7Wj2RzWbJiG8Cfo+P0QEL44OT9B3pw37sMPid4HNAbJ5ONgp6mk4uDstXPk5HS0Gnyv2PvMxVt7zOl7/xFFde8yh/8+UH+dSnr+Dhu+7g7/7kP3F459t0Gg1FZCToSVdXIrxwgnwyq8rb/Xt7mRydxTsTQs8VVMdHuL9qzelFWlUD31yAiD9Ku1qmkM3gnY8wNuRWAT3oD5HLmXopAEwi9Chr1j6uANi778j5J0UkEIa8wqYSzEy6ObTrIHNDZ+j4Z2iF3LRSQRqpEK1slE4uZu64Uj6mllxrFWJQyXGgZ5JXjqS466dH+dK3f8lVN23iqqvvxTnQx3MP3EcxFadp6LQNQ5XhwhaXSvFyUSPs8/OzH7+A5ZwL32xEERwpnKQdJwDIjjcrBvFQDJdjXrXmhFxZJ+exT3npPXaWcDB8yRzyipWrTABkXX/jWrZtWxqSNvvmMsKaSYrv+YgEc+zZ+R5h2whkI7STAdqZCOQTl+y4PIrinWyMTiZKKx2CQpTxYRunrSmGvFXeHjK4+8kuTvacJe11EZhz0q6XacnRWlYaohF11CYAVAtyNGbgdzg4vXkzPbsPMucMKJquRmgWe4oSA+olXZXbE6PT1EtliukMExY3k5Y5Tp0YIJVMqVb/knurGLBkBd+75V5eePH18+io3Q+FSKczuKd9eOeTnOodYqSvF2oFyEXoFOOmr0vwK4jvx+mI2ecFgCjtVIhO3EM75KLjn6bsmyUfCDI+6mb87BgYGTKRgDrwbFY15fOe6QW1m5IO1XyAnATpGlPvHUAfHcBlGWVi0Eo2Lh1faafrJlASC6S7XDawjEwTDcbpNGvMzvjp75tkwmKnVDLwzHsolc04sOKOux46D8DNt97Pz55+UT0hB6LT0y5GRyzYphwEvElm7AE8cwl2bt9NyjcD9QKdYoJWPkYlFaBdjNMuJuhoCRUMO2Ilcj08S9NrpzM/BQs28EyB1woRNynnOIZYDnU1Q+QYd6mKsCHnf0ZBNUOFWMUWAswIAMNn8DunVEySDCCVqrhAQzNUGhQAWrUSLqeX8bFp2jK4EUxwtm+SmelZdc5hnZxSE+sKgNvvfPA8ALfcdj9PP/OKosPjlklcM7NEwlEC3jD2SR/Tdj8z00HGLXPs3b2fbNQH1TytfIJCyEM9E6VTTC4uASBGJxWkE52nHZimPT9Fa3aC+twU1XkbWdcEejJEMR1X+d8+7kaTsTgjj5ZJq4guVVxJ1xnvPUOs+yh1+wS+KQuj5yzkkibhkXQo/QMFgIzeVQ3i0STDgw6yiYRimmNDU7hdZkdY5hWDi6dEK267/QHFAFfd/Si33/UQ9973I3Td7AmKSHka9EVUCrFOzGGb8uKaiWAZW2DnW7vxumX+V4dSVrlCp3ARALmYihGdpJ9OdM4Ewe9En50i4Zgk6XJy+t297HhjD+ND08rPpWrLxuOqNqBeIZ/Ls+AJM/LOXgo9RyDi4/jho1iGplRq7NTL5FJpdRYgbS8BQUbytEIOp22BzOKInvQs7Dan0kmGPOx2c1BzxS23rVMWIOtOYYO3308yKbW+KTIHFPTFFI0cOufAbgtinQxgGfGQyRQZHhzk8J49lCUYtgwoCRlKmACIG0hAlAyRDtFO+CCxAJkAJIPEbZOM9JwmFowpsxWTl5lBCWTUy+jZHA6bD8uQldy8m1JwjqGebg7u72HG5qWQzkKjpoJ0NmVag7IEQ1dH6gvzQSpGSfUq5RxzatKcG5qfX8BiMadhV3zv1ntZqgdkCRv0LlzomMjZgM8Toe/EJKMjM9hsAcYtfkaHpxcBKvDOzl7e3X2Egb4+sqEFKKWgKa1wTcUJyllVBAkoxaiPmGeGsNtBxONWdT6Nssrn8VCUWklq/4o63LRNzGEZcrF96y66j/ewe9cBdu84xowjyLRNAqVOp1ZFLxQJ+WSWyDgPgJTH8XDcnFmQUj6dJB6NKA5gGbExOjxhAnDj9+5Viq9e8xhrpDX23ZVYrTPnASgZOu4ZL2PDLqYmF5ia8DM86GZ+zgQpGIxy+pSTvtMzbHuzm+df3MXGjbvYv+cgA6dOYB06w9zUEEmPg1Y6SiUaImQZ4b2Nr2EbHUEvaCTCcVKRhLrxdk3MWMPnDtF1oI+D+05y333PsOHFnZw7PcNAvxP7lAenbZ5mtaoKIlHS7wlSSGbVuFzNMBQAchAiZ4jSL0jEouSzGfwLXg7t68UjzV0B4IYb16o6QPqCd39/vQKgv3/kPADNZoOZGTdOxxzjY3OMWxYYOucknzeLJYfdQ2+PldNnpuk96eT1bWfZuOUsL2/s5uln9/CTn73Nwz/cxBMP/QRvdxeRkyc5+9Z2znT1EPaFSIbjas5ImpnNsqZGZIOzUZ57Zgu/fuktVt/zDP/9s7fx1a+v5MiBs1hG51Usck8vqHNH6f7K8Xk8mGDBHaBulJUV1Eslc3ZJHdXVVGfYt+Ajm8rjdnoJhSImAFIBivJmIHyE625Yy5GjvecBEJEGwtn+IQbOWBkbmWfgrE3V1DJlMTI0w6lTTvrPuunpmeCtHSfZtnOQbTuG2PD6KbbtPMeZs04GB6cYOjeB0z6rDlylnJaWNzRUqpM+ftgTYeDUBKtW/RNf+vJtPP7j3/A//tdK/uJv1vDHf3496x56iRm7n/ExF4l4QvUgJU60amXy6RxOq4dUNKkOSyUg6jk5VdbpNGpkk5IVxhk8O0EhWyDo96sfhqy49Y4HuOGm7/Od767hW99Zxd9/7bu8/sb2SwAQkTbSqRMW+k+7ODcg4yYdVVT0n7Fx7NgkfaddnOm30z9g5a2d59i2Y4BXN+3jmV9t4ZEn3uLaO1/lGze/wrfvfJU779/MEz/fy7vvDTB0zsrkoA3rkJPdO3u598Hn+c61D7P2/l/xua+s4QtXrefy7zzFV771M/7m8ofYvesEC/Mhmo2KSn85ifIVg1qpxOy0F5fTjA3qJFr6CDKaWy3TrJYYGZziZM+IauIaWpFwKGL+ZujzX/wmX/jSN/m7L3+Lz3/panaqhselItzgZO8Y3cet9J2yqGsyYtt3apJDh85x6rSb0/12PAt+uk9Y2Luvm69dsYovXvUEax7ezrZdZxkedTPtCjI44mLrzn7uffQtvnHdL7julp/z2PpX+OVzO3l1UxdPPvMe3135a65d9RrXr3mdG9e+wffu2cJf/8Pj3LvuF9SrVdUBTsUzFFIynWYoJSVdWydnCQXiKjhKrVDWdVoyrt9u4J2XUR+r6gdMO52UdMMEYOvWHfT2nsLhnCaZkrnfDx4rPdE7xJ7d/Rw/NkSn0yKbzdPXN8HklJueE1a6usfVxOnc3CxXXHMv6x5/k1Nn7Gqq2zT5BrRlulRaUjVVrXk8Ud56d4Db7t3IX1/5BJ//Pz/lipue59srN/KdVa9x7crXuGH161x/9xt8+ovrePJpc5JF1zTcMz7KmqHMXFJgOplmSnEVDxW9TDKSVAPVQo3lXDCfTSsaLCI/0UnHYh/+q7ElEer43HMvKWZYKGjs3XuMA/tP47C7SKUyHO8aJBpJ4HR62H9gEJdrgR/+6Fese+g15maDqjUmJooMRFQr5tiMOvWRer1AR/1+sEW1XKL31BSrf7CFL37zab567bNcc9vL/OMdL3P1zc/zuSt+wpeuepRgIKgOQMdHZ3A7A8r0pQMtShpaHrvVg2XYRTiQJOSPq8+VgQtDWut08Ho9ypqlIIoHgxd+PCmKSiOkUqlSMsrqUeS5517kv/7pZ+g73a/+NwydeDyJ3eZSNPnUiVGVCUQCgThP/ctGHlr3LFPjs7inPcy6vNhtbjyzPuWTAoKc48tZnRQxauBS+HtVipMG5ZJBz0kb9zy6na9f/wKX3/giX/n2U3zmCw+yZ5/5Q654OEr3kTGiobSaNlHHbIauusRS+Iycm8E6scDsTIBWs0YunVMHvjJ3VDKK+HxeNShxXvklsU66cdrncLsWSMRSHD1ynL/9wuVcfc0NlBZHZpZLMBDl8CFpNLbVL71e27CNQlYzzbxdUzssA1bJeEb55+jQNIVMXuVpBcIih5eevklndejUKGkaB7ss3H7fG1z2v/+Jex/5jdr5cDDEq6/uZHx0jlQiRyohvzQxq0DpBXjnw4ycczE66GLa4VXWFQkl8XujNGSynY4a/1uu+3kR/uz1RPDM+Vi1eh1f+vtvsHXLHmzWeRyOeeLxNI2Lemois+4FDh3s4dlfvkBeDh1aDUVGpJ6XWT9haLLzWk7jeJeFQ+8NkYgJf5f6fZG6yuyRmkGUMZmCeq/Ei5Km8/auPvzeIM16lZtu+zFr7nuBkC9NMpYiHIiqswjpBcjPc6KBOJYRN6NDMtccpdOuM+sK4ZkNk4hlaLfrlyj/fwE3bTljGz4pQAAAAABJRU5ErkJggg==';

  let customTitle = '带薪思考 · 灵感缓存区';
  let pureVideoMode = false;
  let profiles = {
    portrait: { rightScale: 0.62, bottomScale: 0.72, ctrlScale: 0.78, danmuScale: 0.58 },
    landscape: { rightScale: 0.48, bottomScale: 0.62, ctrlScale: 0.62, danmuScale: 0.48 }
  };

  try {
    const saved = JSON.parse(localStorage.getItem(STORAGE_KEY) || 'null');
    if (saved && saved.portrait && saved.landscape) {
      profiles = saved;
    }
  } catch {}

  function saveProfiles() {
    try {
      localStorage.setItem(STORAGE_KEY, JSON.stringify(profiles));
    } catch {}
  }

  function activeProfile() {
    return window.innerWidth > window.innerHeight ? profiles.landscape : profiles.portrait;
  }

  function applyStealthBranding() {
    if (document.title !== customTitle) {
      document.title = customTitle;
    }

    const rogueIcons = document.querySelectorAll('link[rel*="icon"]:not([data-dy-mini-icon="1"])');
    const existing = document.querySelector('link[data-dy-mini-icon="1"]');
    if (rogueIcons.length > 0 || !existing || existing.href !== XIAOFEIYU_ICON_URL) {
      document.querySelectorAll('link[rel*="icon"]').forEach(el => el.remove());
      const link = document.createElement('link');
      link.rel = 'icon';
      link.type = 'image/png';
      link.href = XIAOFEIYU_ICON_URL;
      link.setAttribute('data-dy-mini-icon', '1');
      (document.head || document.documentElement).appendChild(link);
    }
  }

  function applyScaleVars() {
    const p = activeProfile();
    const root = document.documentElement;
    root.style.setProperty('--dy-mini-right-scale', String(p.rightScale));
    root.style.setProperty('--dy-mini-bottom-scale', String(p.bottomScale));
    root.style.setProperty('--dy-mini-ctrl-scale', String(p.ctrlScale));
    root.style.setProperty('--dy-mini-danmu-scale', String(p.danmuScale));
    if (pureVideoMode) {
      root.setAttribute('data-dy-pure-mode', '1');
    } else {
      root.removeAttribute('data-dy-pure-mode');
    }
  }

  let lastFullScan = 0;
  function scanCompactElements(forceFull = false) {
    applyStealthBranding();
    applyScaleVars();

    if (window.innerWidth > MAX_MINI_WIDTH && window.innerHeight > 460) {
      return;
    }

    // Lightweight scan for top-left close (X) & top-right message pill (throttled to <= once per 1.5s)
    const now = performance.now();
    if (!forceFull && now - lastFullScan < 1500) {
      return;
    }
    lastFullScan = now;

    const candidates = document.querySelectorAll('button:not([data-dy-mini-close]):not([data-dy-mini-msg]), div:not([data-dy-mini-close]):not([data-dy-mini-msg])');
    const vw = window.innerWidth;
    for (let i = 0; i < candidates.length; i++) {
      const el = candidates[i];
      if (el.childElementCount > 4) continue;
      const rect = el.getBoundingClientRect();
      if (rect.width <= 0 || rect.height <= 0 || rect.top > 160) continue;

      if (rect.left >= 0 && rect.left < 160 &&
          rect.width >= 28 && rect.width <= 120 &&
          rect.height >= 28 && rect.height <= 120 &&
          Math.abs(rect.width - rect.height) <= 18 &&
          (el.textContent || '').trim() === '' &&
          el.querySelector('svg') &&
          !el.closest('[data-dy-mini-close="1"]') &&
          !el.closest('xg-controls')) {
        el.setAttribute('data-dy-mini-close', '1');
      } else if (rect.top < 140 &&
          rect.right > vw * 0.55 &&
          rect.width >= 60 && rect.width <= 180 &&
          rect.height >= 24 && rect.height <= 56 &&
          (el.textContent || '').trim().startsWith('消息')) {
        el.setAttribute('data-dy-mini-msg', '1');
      }
    }
  }

  function profilesEqual(a, b) {
    return a.portrait.rightScale === b.portrait.rightScale &&
      a.portrait.bottomScale === b.portrait.bottomScale &&
      a.portrait.ctrlScale === b.portrait.ctrlScale &&
      a.portrait.danmuScale === b.portrait.danmuScale &&
      a.landscape.rightScale === b.landscape.rightScale &&
      a.landscape.bottomScale === b.landscape.bottomScale &&
      a.landscape.ctrlScale === b.landscape.ctrlScale &&
      a.landscape.danmuScale === b.landscape.danmuScale;
  }

  function pollClientConfig() {
    try {
      chrome.runtime.sendMessage({ type: 'get-ui-config' }, (resp) => {
        if (chrome.runtime.lastError || !resp || !resp.ok || !resp.data) return;
        const { portrait, landscape, pureVideoMode: nextPure, customTitle: nextTitle } = resp.data;
        let changed = false;
        if (typeof nextTitle === 'string' && nextTitle.trim() && nextTitle.trim() !== customTitle) {
          customTitle = nextTitle.trim();
          applyStealthBranding();
        }
        if (typeof nextPure === 'boolean' && nextPure !== pureVideoMode) {
          pureVideoMode = nextPure;
          changed = true;
        }
        if (portrait && landscape && !profilesEqual(profiles, { portrait, landscape })) {
          profiles = { portrait, landscape };
          saveProfiles();
          changed = true;
        }
        if (changed) {
          applyScaleVars();
        }
      });
    } catch {}
  }

  // Watch ONLY <head>/<title> for title resets — zero reflow overhead on video/danmu DOM mutations!
  const titleObserver = new MutationObserver(applyStealthBranding);
  if (document.head) {
    titleObserver.observe(document.head, { childList: true, subtree: true, characterData: true });
  }

  let resizeTimer = 0;
  window.addEventListener('resize', () => {
    applyScaleVars();
    clearTimeout(resizeTimer);
    resizeTimer = setTimeout(() => scanCompactElements(true), 200);
  });

  setInterval(() => scanCompactElements(false), 1800);
  setInterval(pollClientConfig, 450);
  pollClientConfig();
  scanCompactElements(true);
})();
